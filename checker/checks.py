# Every check returns (success, response_ms, error)

import platform
import re
import socket
import subprocess
import time

import requests

TIMEOUT_SECONDS = 5


def check_http(url):
    start = time.perf_counter()
    try:
        response = requests.get(url, timeout=TIMEOUT_SECONDS, stream=True)
        response.close()
    except requests.Timeout:
        return False, None, "No answer in time"
    except requests.exceptions.SSLError:
        return False, None, "Problem with the site's certificate"
    except requests.ConnectionError:
        return False, None, "Can't connect"
    except requests.RequestException as e:
        return False, None, type(e).__name__

    ms = round((time.perf_counter() - start) * 1000)
    if response.status_code >= 400:
        return False, ms, f"HTTP {response.status_code}"
    return True, ms, None


def check_ping(host):
    if platform.system() == "Windows":
        command = ["ping", "-4", "-n", "1", "-w", str(TIMEOUT_SECONDS * 1000), host]
    else:
        command = ["ping", "-4", "-c", "1", "-W", str(TIMEOUT_SECONDS), host]

    try:
        result = subprocess.run(command, capture_output=True, text=True,
                                errors="replace", timeout=TIMEOUT_SECONDS + 5)
    except subprocess.TimeoutExpired:
        return False, None, "No answer in time"
    return read_ping_output(result.stdout)


def read_ping_output(text):
    # Can't trust the exit code here. Windows counts "host unreachable" as a success,
    # but only a real reply has a TTL in it.
    if not re.search(r"ttl=\d+", text, re.IGNORECASE):
        return False, None, "No reply"
    match = re.search(r"[=<]\s*(\d+)(?:\.\d+)?\s*ms", text)
    return True, int(match.group(1)) if match else None, None


def check_tcp(target):
    host, port = target.rsplit(":", 1)
    start = time.perf_counter()
    try:
        # Just open the connection and hang up, no need to send anything
        with socket.create_connection((host, int(port)), timeout=TIMEOUT_SECONDS):
            ms = round((time.perf_counter() - start) * 1000)
    except TimeoutError:
        return False, None, "No answer in time"
    except ConnectionRefusedError:
        return False, None, "Port is closed"
    except socket.gaierror:
        return False, None, "Can't find that address"
    except OSError:
        return False, None, "Can't connect"
    return True, ms, None


CHECKS = {
    "Ping": check_ping,
    "Http": check_http,
    "Tcp": check_tcp,
}
