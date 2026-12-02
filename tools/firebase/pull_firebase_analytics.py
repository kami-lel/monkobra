"""Pulls anonymous play-analytics runs from Firestore for local reports."""

import json
import urllib.error
import urllib.parse
import urllib.request

FIRESTORE_URL = 'https://firestore.googleapis.com/v1'
AUTH_URL = 'https://identitytoolkit.googleapis.com/v1'
RUNS_COLLECTION = 'analyticsRuns'
PAGE_SIZE = 300
SUPPORTED_FORMAT = 1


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
