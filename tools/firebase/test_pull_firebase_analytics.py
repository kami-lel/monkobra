"""Offline tests for the analytics pull: sign-in, paging, and parsing."""

import contextlib
import io
import json
import os
import tempfile
import unittest
from unittest import mock

import pull_firebase_analytics as pull


class FakeTransport:
    """Replays queued replies and records every call it receives."""

    def __init__(self, *replies):
        self.replies = list(replies)
        self.calls = []

    def __call__(self, url, payload=None, token=None):
        self.calls.append((url, payload, token))
        return self.replies.pop(0)


def run_document(name, run):
    """Returns a fake analyticsRuns document holding 1 integer field."""
    return {
        'name': f'projects/p/databases/(default)/documents/'
                f'analyticsRuns/{name}',
        'fields': {'run': {'integerValue': str(run)}},
    }


class SignInTest(unittest.TestCase):

    def test_returns_id_token_for_email_and_password(self):
        transport = FakeTransport({'idToken': 'tok-1'})

        token = pull.sign_in('key-1', 'a@b.c', 'pw', transport)

        self.assertEqual(token, 'tok-1')
        url, payload, _ = transport.calls[0]
        self.assertIn('accounts:signInWithPassword?key=key-1', url)
        self.assertEqual(payload['email'], 'a@b.c')
        self.assertEqual(payload['password'], 'pw')
        self.assertTrue(payload['returnSecureToken'])

    def test_raises_when_reply_has_no_token(self):
        transport = FakeTransport({})

        with self.assertRaises(pull.PullError):
            pull.sign_in('key-1', 'a@b.c', 'pw', transport)


class ListRunDocumentsTest(unittest.TestCase):

    def test_follows_page_tokens_until_the_last_page(self):
        transport = FakeTransport(
            {'documents': [run_document('a', 1)], 'nextPageToken': 'p2'},
            {'documents': [run_document('b', 2)]},
        )

        docs = list(pull.list_run_documents('proj', 'tok', transport))

        self.assertEqual([pull.document_id(d) for d in docs], ['a', 'b'])
        first_url = transport.calls[0][0]
        second_url = transport.calls[1][0]
        self.assertIn('/documents/analyticsRuns?', first_url)
        self.assertIn('pageSize=300', first_url)
        self.assertNotIn('pageToken', first_url)
        self.assertIn('pageToken=p2', second_url)

    def test_sends_the_id_token_on_every_page(self):
        transport = FakeTransport(
            {'documents': [run_document('a', 1)], 'nextPageToken': 'p2'},
            {'documents': []},
        )

        list(pull.list_run_documents('proj', 'tok', transport))

        self.assertEqual([call[2] for call in transport.calls],
                         ['tok', 'tok'])

    def test_empty_collection_yields_nothing(self):
        transport = FakeTransport({})

        docs = list(pull.list_run_documents('proj', 'tok', transport))

        self.assertEqual(docs, [])


class ParseTest(unittest.TestCase):

    def test_parses_scalar_values(self):
        fields = {
            'appVersion': {'stringValue': '1.2.0'},
            'run': {'integerValue': '3'},
            'score': {'doubleValue': 2.5},
            'won': {'booleanValue': True},
            'updatedAt': {'timestampValue': '2026-12-02T10:00:00Z'},
            'note': {'nullValue': None},
        }

        parsed = pull.parse_fields(fields)

        self.assertEqual(parsed, {
            'appVersion': '1.2.0',
            'run': 3,
            'score': 2.5,
            'won': True,
            'updatedAt': '2026-12-02T10:00:00Z',
            'note': None,
        })

    def test_parses_nested_map_and_array(self):
        value = {'mapValue': {'fields': {
            'tags': {'arrayValue': {'values': [
                {'stringValue': 'x'}, {'integerValue': '7'},
            ]}},
            'empty': {'arrayValue': {}},
        }}}

        self.assertEqual(pull.parse_value(value),
                         {'tags': ['x', 7], 'empty': []})

    def test_document_without_fields_parses_to_empty_dict(self):
        self.assertEqual(pull.parse_document({'name': 'x/y'}), {})

    def test_unknown_value_type_raises(self):
        with self.assertRaises(pull.PullError):
            pull.parse_value({'geoPointValue': {}})

    def test_document_id_is_last_path_segment(self):
        self.assertEqual(pull.document_id(run_document('uid_s_1', 1)),
                         'uid_s_1')


def run_fields(uid, started, run, height=1.0, **overrides):
    """Returns the fields of 1 analyticsRuns document, json included."""
    document = {
        'playledger': 1,
        'report': {'title': 'Game', 'run': []},
        'session': {
            'title': started,
            'subtitle': 'Game v1.0',
            'runs': [{'fields': {'height': height, 'run': run}}],
        },
    }
    fields = {
        'uid': uid,
        'sessionStart': started,
        'run': run,
        'appVersion': '1.0',
        'source': 'release',
        'platform': 'WindowsPlayer',
        'json': json.dumps(document),
    }
    fields.update(overrides)
    return fields


class MergeSessionsTest(unittest.TestCase):

    def test_groups_runs_by_uid_and_session_start(self):
        docs = [
            ('d1', run_fields('u1', 's1', 1)),
            ('d2', run_fields('u1', 's2', 1)),
            ('d3', run_fields('u2', 's1', 1)),
            ('d4', run_fields('u1', 's1', 2)),
        ]

        sessions, skipped = pull.merge_sessions(docs)

        self.assertEqual(skipped, [])
        self.assertEqual([(s['uid'], s['sessionStart']) for s in sessions],
                         [('u1', 's1'), ('u1', 's2'), ('u2', 's1')])
        self.assertEqual(len(sessions[0]['playledger']['session']['runs']),
                         2)

    def test_orders_runs_by_run_number_not_arrival(self):
        docs = [
            ('d3', run_fields('u1', 's1', 3, height=3.0)),
            ('d1', run_fields('u1', 's1', 1, height=1.0)),
            ('d2', run_fields('u1', 's1', 2, height=2.0)),
        ]

        sessions, _ = pull.merge_sessions(docs)

        runs = sessions[0]['playledger']['session']['runs']
        self.assertEqual([r['fields']['height'] for r in runs],
                         [1.0, 2.0, 3.0])

    def test_session_keeps_title_subtitle_and_report(self):
        sessions, _ = pull.merge_sessions(
            [('d1', run_fields('u1', 's1', 1))])

        playledger = sessions[0]['playledger']
        self.assertEqual(playledger['playledger'], 1)
        self.assertEqual(playledger['report'], {'title': 'Game', 'run': []})
        self.assertEqual(playledger['session']['title'], 's1')
        self.assertEqual(playledger['session']['subtitle'], 'Game v1.0')
        self.assertEqual(sessions[0]['appVersion'], '1.0')
        self.assertEqual(sessions[0]['source'], 'release')

    def test_skips_bad_documents_and_keeps_the_good_runs(self):
        docs = [
            ('good1', run_fields('u1', 's1', 1)),
            ('bad-json', run_fields('u1', 's1', 2, json='{not json')),
            ('bad-version', run_fields('u1', 's1', 3,
                                        json='{"playledger": 2}')),
            ('two-runs', run_fields('u1', 's1', 4)),
            ('no-uid', dict(run_fields('u1', 's1', 5), uid=None)),
            ('bad-run', dict(run_fields('u1', 's1', 6), run='six')),
            ('good2', run_fields('u1', 's1', 7)),
        ]
        docs[3][1]['json'] = json.dumps({
            'playledger': 1,
            'report': {'title': 'Game', 'run': []},
            'session': {'title': 's1', 'runs': [{}, {}]},
        })

        sessions, skipped = pull.merge_sessions(docs)

        self.assertEqual(len(sessions), 1)
        runs = sessions[0]['playledger']['session']['runs']
        self.assertEqual(len(runs), 2)
        self.assertEqual(sorted(doc for doc, _ in skipped),
                         ['bad-json', 'bad-run', 'bad-version', 'no-uid',
                          'two-runs'])

    def test_duplicate_run_number_is_skipped(self):
        docs = [
            ('first', run_fields('u1', 's1', 1, height=1.0)),
            ('again', run_fields('u1', 's1', 1, height=9.0)),
        ]

        sessions, skipped = pull.merge_sessions(docs)

        runs = sessions[0]['playledger']['session']['runs']
        self.assertEqual(runs[0]['fields']['height'], 1.0)
        self.assertEqual(skipped, [('again', 'duplicate run number')])

    def test_session_with_only_bad_documents_is_omitted(self):
        docs = [('bad', run_fields('u1', 's1', 1, json='[]'))]

        sessions, skipped = pull.merge_sessions(docs)

        self.assertEqual(sessions, [])
        self.assertEqual(skipped, [('bad', 'json is not an object')])


class FakeRender:
    """Records each render call and answers with a fixed result."""

    def __init__(self, answer=True):
        self.answer = answer
        self.calls = []

    def __call__(self, json_path, md_dir):
        self.calls.append((json_path, md_dir))
        return self.answer


def session_for(**overrides):
    """Returns 1 merged session as merge_sessions builds it."""
    session = {
        'uid': 'abcdef123456XYZ',
        'sessionStart': '2026-12-02_10_00_00',
        'appVersion': '1.2.0',
        'source': 'release',
        'platform': 'WindowsPlayer',
        'playledger': {'playledger': 1, 'report': {}, 'session': {}},
    }
    session.update(overrides)
    return session


class WriteReportsTest(unittest.TestCase):

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.folder = self.tmp.name

    def tearDown(self):
        self.tmp.cleanup()

    def test_names_json_and_md_with_the_shared_stem(self):
        render = FakeRender()

        results = pull.write_reports([session_for()], self.folder, render)

        stem = '02026-12-02_10_00_00-release-abcdef'
        self.assertEqual(results, [(stem, 'rendered')])
        json_path = os.path.join(self.folder, 'json', 'v1.2.0',
                                 stem + '.json')
        self.assertTrue(os.path.isfile(json_path))
        self.assertEqual(render.calls[0][0], json_path)

    def test_writes_json_and_hands_md_folder_to_render(self):
        render = FakeRender()

        pull.write_reports([session_for()], self.folder, render)

        with open(render.calls[0][0], encoding='utf-8') as file:
            written = json.load(file)
        self.assertEqual(written, {'playledger': 1, 'report': {},
                                   'session': {}})
        self.assertEqual(render.calls[0][1],
                         os.path.join(self.folder, 'md', 'v1.2.0'))

    def test_missing_playledger_keeps_json_and_prints_install(self):
        results = pull.write_reports(
            [session_for()], self.folder, FakeRender(answer=False))

        stem, status = results[0]
        self.assertIn('json kept', status)
        self.assertIn(pull.PLAYLEDGER_INSTALL, status)
        self.assertTrue(os.path.isfile(os.path.join(
            self.folder, 'json', 'v1.2.0', stem + '.json')))

    def test_unsafe_app_version_writes_nothing(self):
        for version in ('../evil', 'a/b', '..', ''):
            render = FakeRender()

            results = pull.write_reports(
                [session_for(appVersion=version)], self.folder, render)

            self.assertEqual(results[0][1], 'name text not written')
            self.assertEqual(render.calls, [])
        self.assertEqual(os.listdir(self.folder), [])

    def test_rerun_overwrites_the_same_files(self):
        first = session_for()
        second = session_for(playledger={'playledger': 1, 'report': {'t': 2},
                                         'session': {}})

        pull.write_reports([first], self.folder, FakeRender())
        pull.write_reports([second], self.folder, FakeRender())

        json_path = os.path.join(self.folder, 'json', 'v1.2.0',
                                 '02026-12-02_10_00_00-release-abcdef.json')
        with open(json_path, encoding='utf-8') as file:
            self.assertEqual(json.load(file)['report'], {'t': 2})

    def test_render_markdown_reports_missing_playledger(self):
        with mock.patch('pull_firebase_analytics.importlib.util.find_spec',
                        return_value=None):
            rendered = pull.render_markdown('x.json', self.folder)

        self.assertFalse(rendered)
        self.assertEqual(os.listdir(self.folder), [])


def analytics_document(uid='u1abcdef', run=1):
    """Returns 1 Firestore analyticsRuns document for main() to read."""
    playledger = {'playledger': 1, 'report': {'title': 'Game'},
                  'session': {'title': 'T', 'runs': [{'fields': {'s': 5}}]}}
    fields = {
        'uid': {'stringValue': uid},
        'sessionStart': {'stringValue': '2026-12-02_10_00_00'},
        'run': {'integerValue': str(run)},
        'appVersion': {'stringValue': '1.0'},
        'source': {'stringValue': 'release'},
        'platform': {'stringValue': 'WindowsPlayer'},
        'json': {'stringValue': json.dumps(playledger)},
    }
    name = 'projects/p1/databases/(default)/documents/analyticsRuns/doc'
    return {'name': f'{name}{run}', 'fields': fields}


class CommandLineTest(unittest.TestCase):

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = self.tmp.name
        self.config = os.path.join(self.dir, 'config.json')

    def tearDown(self):
        self.tmp.cleanup()

    def write_config(self, text):
        with open(self.config, 'w', encoding='utf-8') as file:
            file.write(text)

    def test_folder_is_required_and_fails_before_sign_in(self):
        with mock.patch.object(pull, 'sign_in') as sign_in, \
                contextlib.redirect_stderr(io.StringIO()), \
                self.assertRaises(SystemExit) as caught:
            pull.main([])

        self.assertEqual(caught.exception.code, 2)
        sign_in.assert_not_called()

    def test_help_prints_the_pull_command(self):
        out = io.StringIO()
        with contextlib.redirect_stdout(out), \
                self.assertRaises(SystemExit) as caught:
            pull.main(['--help'])

        self.assertEqual(caught.exception.code, 0)
        self.assertIn(pull.USAGE, ' '.join(out.getvalue().split()))

    def test_load_config_returns_project_and_key(self):
        self.write_config('{"projectId": "p1", "webApiKey": "k1"}')

        self.assertEqual(pull.load_config(self.config), ('p1', 'k1'))

    def test_missing_config_names_the_file_only(self):
        with self.assertRaises(pull.PullError) as caught:
            pull.load_config(self.config)

        self.assertIn('config not found', str(caught.exception))

    def test_invalid_json_never_echoes_the_key(self):
        self.write_config('{"webApiKey": "SECRET-KEY-123"')

        with self.assertRaises(pull.PullError) as caught:
            pull.load_config(self.config)

        self.assertNotIn('SECRET-KEY-123', str(caught.exception))

    def test_config_missing_a_field_is_rejected(self):
        self.write_config('{"projectId": "p1"}')

        with self.assertRaises(pull.PullError):
            pull.load_config(self.config)

    def test_main_pulls_writes_and_prints_without_secrets(self):
        self.write_config('{"projectId": "p1", "webApiKey": "KEY-SECRET"}')
        out = io.StringIO()
        folder = os.path.join(self.dir, 'out')

        with mock.patch.object(pull, 'sign_in',
                               return_value='TOKEN-SECRET'), \
                mock.patch.object(pull, 'list_run_documents',
                                  return_value=[analytics_document()]), \
                mock.patch('pull_firebase_analytics.importlib.util.'
                           'find_spec', return_value=None), \
                contextlib.redirect_stdout(out):
            code = pull.main(['--config', self.config, folder],
                             read_email=lambda _: 'a@b.c',
                             read_password=lambda _: 'PW-SECRET')

        self.assertEqual(code, 0)
        text = out.getvalue()
        self.assertIn('1 session(s) from 1 run document(s)', text)
        for secret in ('KEY-SECRET', 'TOKEN-SECRET', 'PW-SECRET'):
            self.assertNotIn(secret, text)
        self.assertTrue(os.path.isfile(os.path.join(
            folder, 'json', 'v1.0',
            '02026-12-02_10_00_00-release-u1abcd.json')))

    def test_sign_in_failure_exits_1_and_hides_the_password(self):
        self.write_config('{"projectId": "p1", "webApiKey": "KEY-SECRET"}')
        err = io.StringIO()

        with mock.patch.object(pull, 'sign_in',
                               side_effect=pull.PullError(
                                   'HTTP 400: INVALID_PASSWORD')), \
                mock.patch.object(pull, 'list_run_documents') as listing, \
                contextlib.redirect_stderr(err):
            code = pull.main(['--config', self.config, self.dir],
                             read_email=lambda _: 'a@b.c',
                             read_password=lambda _: 'PW-SECRET')

        self.assertEqual(code, 1)
        self.assertIn('INVALID_PASSWORD', err.getvalue())
        self.assertNotIn('PW-SECRET', err.getvalue())
        listing.assert_not_called()


if __name__ == '__main__':
    unittest.main()
