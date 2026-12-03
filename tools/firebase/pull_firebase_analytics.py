"""Pulls anonymous play-analytics runs from Firestore for local reports."""

import argparse
import getpass
import importlib.util
import json
import os
import re
import subprocess
import sys
import urllib.error
import urllib.parse
import urllib.request

FIRESTORE_URL = 'https://firestore.googleapis.com/v1'
AUTH_URL = 'https://identitytoolkit.googleapis.com/v1'
RUNS_COLLECTION = 'analyticsRuns'
PAGE_SIZE = 300
SUPPORTED_FORMAT = 1
# letters, digits, dot, underscore, plus, dash; never a path separator
SAFE_NAME = re.compile(r'[0-9A-Za-z][0-9A-Za-z._+-]*\Z')
PLAYLEDGER_INSTALL = ('python -m pip install "git+https://github.com/'
                      'kami-lel/u3d-playledger-md.git@v1.0.0'
                      '#subdirectory=md-report-generator"')


class PullError(Exception):
    """Raised on a failed request or an unreadable document; holds no secret."""


def http_json(url, payload=None, token=None):
    """Sends a JSON request, GET unless given a payload; returns the reply."""
    headers = {'Accept': 'application/json'}
    data = None
    if payload is not None:
        data = json.dumps(payload).encode('utf-8')
        headers['Content-Type'] = 'application/json'
    if token is not None:
        headers['Authorization'] = f'Bearer {token}'
    request = urllib.request.Request(url, data=data, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            return json.load(response)
    except urllib.error.HTTPError as error:
        # the url holds the web API key, so only the reply text is shown
        raise PullError(f'HTTP {error.code}: {_error_text(error)}') from None
    except urllib.error.URLError as error:
        raise PullError(f'network error: {error.reason}') from None


def _error_text(error):
    """Returns the message Google gave in an error reply, or its reason."""
    try:
        return json.load(error)['error']['message']
    except (ValueError, KeyError, TypeError):
        return error.reason


def sign_in(api_key, email, password, transport=http_json):
    """Returns the ID token of a reader signed in with email and password."""
    query = urllib.parse.urlencode({'key': api_key})
    url = f'{AUTH_URL}/accounts:signInWithPassword?{query}'
    body = {'email': email, 'password': password, 'returnSecureToken': True}
    token = transport(url, body).get('idToken')
    if not token:
        raise PullError('sign-in returned no ID token')
    return token


def list_run_documents(project_id, id_token, transport=http_json):
    """Yields every analyticsRuns document, following each page token."""
    base = (f'{FIRESTORE_URL}/projects/{project_id}'
            f'/databases/(default)/documents/{RUNS_COLLECTION}')
    page_token = None
    while True:
        query = {'pageSize': PAGE_SIZE}
        if page_token is not None:
            query['pageToken'] = page_token
        url = f'{base}?{urllib.parse.urlencode(query)}'
        reply = transport(url, None, id_token)
        yield from reply.get('documents', [])
        page_token = reply.get('nextPageToken')
        if not page_token:
            return


def document_id(document):
    """Returns the last path segment of a document, its id."""
    return document['name'].rsplit('/', 1)[-1]


def parse_document(document):
    """Returns the fields of a document as a plain dict."""
    return parse_fields(document.get('fields', {}))


def parse_fields(fields):
    """Converts a map of Firestore values into a plain dict."""
    return {name: parse_value(value) for name, value in fields.items()}


def parse_value(value):
    """Converts 1 Firestore REST value into its plain Python form."""
    if 'stringValue' in value:
        return value['stringValue']
    if 'integerValue' in value:
        return int(value['integerValue'])
    if 'doubleValue' in value:
        return float(value['doubleValue'])
    if 'booleanValue' in value:
        return value['booleanValue']
    if 'timestampValue' in value:
        return value['timestampValue']
    if 'nullValue' in value:
        return None
    if 'mapValue' in value:
        return parse_fields(value['mapValue'].get('fields', {}))
    if 'arrayValue' in value:
        items = value['arrayValue'].get('values', [])
        return [parse_value(item) for item in items]
    raise PullError('unsupported Firestore value type')


def merge_sessions(documents):
    """Returns (sessions, skipped) from (doc_id, fields) pairs of runs.

    Each session joins the runs of one uid & sessionStart, in run order.
    """
    groups = {}
    skipped = []
    for doc_id, fields in documents:
        try:
            entry = _read_run(doc_id, fields)
        except PullError as error:
            skipped.append((doc_id, str(error)))
            continue
        groups.setdefault(entry['key'], []).append(entry)
    sessions = []
    for key in sorted(groups):
        kept = []
        for entry in sorted(groups[key], key=lambda e: e['run']):
            if kept and kept[-1]['run'] == entry['run']:
                skipped.append((entry['doc_id'], 'duplicate run number'))
                continue
            kept.append(entry)
        if kept:
            sessions.append(_build_session(key, kept))
    return sessions, skipped


def _read_run(doc_id, fields):
    """Returns 1 run entry, or raises PullError naming why it is unusable."""
    uid = fields.get('uid')
    started = fields.get('sessionStart')
    run = fields.get('run')
    if not isinstance(uid, str) or not isinstance(started, str):
        raise PullError('missing uid or sessionStart')
    if not isinstance(run, int) or isinstance(run, bool):
        raise PullError('run is not an integer')
    try:
        document = json.loads(fields.get('json', ''))
    except (TypeError, ValueError):
        raise PullError('json is not readable') from None
    if not isinstance(document, dict):
        raise PullError('json is not an object')
    if document.get('playledger') != SUPPORTED_FORMAT:
        raise PullError('json is not playledger format 1')
    session = document.get('session')
    runs = session.get('runs') if isinstance(session, dict) else None
    if not isinstance(runs, list) or len(runs) != 1:
        raise PullError('json does not hold exactly 1 run')
    return {
        'doc_id': doc_id,
        'key': (uid, started),
        'run': run,
        'meta': fields,
        'document': document,
    }


def _build_session(key, entries):
    """Joins sorted run entries into 1 session with its metadata."""
    first = entries[0]
    session = dict(first['document']['session'])
    session['runs'] = [e['document']['session']['runs'][0] for e in entries]
    return {
        'uid': key[0],
        'sessionStart': key[1],
        'appVersion': first['meta'].get('appVersion'),
        'source': first['meta'].get('source'),
        'platform': first['meta'].get('platform'),
        'playledger': dict(first['document'], session=session),
    }


def session_stem(session):
    """Returns the shared file stem of a session's .json and .md."""
    return (f'0{session["sessionStart"]}-{session["source"]}-'
            f'{session["uid"][:6]}')


def is_safe_name(text):
    """Returns if text is safe as a file or folder name part."""
    return isinstance(text, str) and SAFE_NAME.match(text) is not None


def render_markdown(json_path, md_dir):
    """Renders json_path into md_dir with playledger.

    Returns if the .md was rendered, False when playledger is missing.
    """
    if importlib.util.find_spec('playledger') is None:
        return False
    os.makedirs(md_dir, exist_ok=True)
    command = [sys.executable, '-m', 'playledger', json_path, '-o', md_dir]
    result = subprocess.run(command, capture_output=True, text=True)
    if result.returncode != 0:
        raise PullError('playledger failed: ' + result.stderr.strip()[:200])
    return True


def write_reports(sessions, folder, render=render_markdown):
    """Writes each session's .json and .md under folder; returns results.

    Each result is (label, status): the stem, and 'rendered', the install
    hint when playledger is missing, or the reason the session was skipped.
    """
    results = []
    for session in sessions:
        parts = ('uid', 'sessionStart', 'source', 'appVersion')
        if not all(is_safe_name(session.get(name)) for name in parts):
            results.append(('unsafe session', 'name text not written'))
            continue
        stem = session_stem(session)
        version = f'v{session["appVersion"]}'
        json_dir = os.path.join(folder, 'json', version)
        os.makedirs(json_dir, exist_ok=True)
        json_path = os.path.join(json_dir, stem + '.json')
        with open(json_path, 'w', encoding='utf-8', newline='\n') as file:
            json.dump(session['playledger'], file, ensure_ascii=False,
                      indent=2)
            file.write('\n')
        md_dir = os.path.join(folder, 'md', version)
        if render(json_path, md_dir):
            results.append((stem, 'rendered'))
        else:
            results.append((stem, 'json kept, install: ' + PLAYLEDGER_INSTALL))
    return results


DEFAULT_CONFIG = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    'firebase-config.local.json')
USAGE = ('python tools/firebase/pull_firebase_analytics.py <folder> '
         '[--config tools/firebase/firebase-config.local.json]')


def build_parser():
    """Returns the command-line parser; <folder> is required."""
    parser = argparse.ArgumentParser(
        usage=USAGE,
        description='Pulls cloud play analytics into <folder>.')
    parser.add_argument(
        'folder', help='where the reports land; created when missing')
    parser.add_argument(
        '--config', default=DEFAULT_CONFIG,
        help='Firebase config file (default: firebase-config.local.json)')
    return parser


def load_config(path):
    """Returns (projectId, webApiKey) from a config file, or raises.

    Errors name the file only, never its contents or the key.
    """
    try:
        with open(path, encoding='utf-8') as file:
            config = json.load(file)
    except OSError:
        raise PullError(f'config not found: {path}') from None
    except ValueError:
        raise PullError(f'config is not valid JSON: {path}') from None
    if not isinstance(config, dict):
        raise PullError(f'config is not an object: {path}')
    project_id = config.get('projectId')
    api_key = config.get('webApiKey')
    if not all(isinstance(v, str) and v for v in (project_id, api_key)):
        raise PullError(f'config lacks projectId or webApiKey: {path}')
    return project_id, api_key


def main(argv=None, read_email=input, read_password=getpass.getpass):
    """Runs the pull from the command line; returns the exit code."""
    args = build_parser().parse_args(argv)
    try:
        project_id, api_key = load_config(args.config)
        email = read_email('Reader email: ')
        password = read_password('Reader password: ')
        token = sign_in(api_key, email, password)
        documents = list(list_run_documents(project_id, token))
        runs = [(document_id(d), parse_document(d)) for d in documents]
        sessions, skipped = merge_sessions(runs)
        results = write_reports(sessions, args.folder)
    except PullError as error:
        print(f'error: {error}', file=sys.stderr)
        return 1
    except OSError as error:
        print(f'error: cannot write reports: {error}', file=sys.stderr)
        return 1
    for doc_id, reason in skipped:
        print(f'skipped {doc_id}: {reason}')
    for label, status in results:
        print(f'{label}: {status}')
    print(f'{len(sessions)} session(s) from {len(runs)} run document(s)')
    return 0


if __name__ == '__main__':
    sys.exit(main())
