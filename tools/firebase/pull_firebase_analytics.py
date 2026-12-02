"""Pulls anonymous play-analytics runs from Firestore for local reports."""

import json
import urllib.error
import urllib.parse
import urllib.request

FIRESTORE_URL = 'https://firestore.googleapis.com/v1'
AUTH_URL = 'https://identitytoolkit.googleapis.com/v1'
RUNS_COLLECTION = 'analyticsRuns'
PAGE_SIZE = 300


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
