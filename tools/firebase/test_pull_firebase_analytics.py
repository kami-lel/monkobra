"""Offline tests for the analytics pull: sign-in, paging, and parsing."""

import unittest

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


if __name__ == '__main__':
    unittest.main()
