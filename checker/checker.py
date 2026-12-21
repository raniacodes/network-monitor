import argparse
import os
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import requests

from checks import CHECKS

# Docker keeps it somewhere else
KEY_FILE = Path(os.environ.get("MONITOR_KEY_FILE") or Path(__file__).with_name("key.txt"))


def check_device(api, headers, device):
    check = CHECKS.get(device["checkType"])
    if check is None:
        print(f"  {device['name']}: don't know how to do a {device['checkType']} check")
        return

    success, ms, error = check(device["target"])
    print(f"  {device['name']}: {f'ok, {ms} ms' if success else f'FAILED, {error}'}")

    response = requests.post(f"{api}/api/results", headers=headers, timeout=10, json={
        "deviceId": device["id"],
        "success": success,
        "responseMs": ms,
        "error": error,
    })
    # 404 = someone removed the device while we were checking it
    if response.status_code != 404:
        response.raise_for_status()


def run_once(api, pool):
    # Read it every round so a new key works without a restart
    try:
        headers = {"X-Checker-Key": KEY_FILE.read_text().strip()}
    except FileNotFoundError:
        print("no key.txt yet, run the setup command in the README")
        return

    response = requests.get(f"{api}/api/devices", headers=headers, timeout=10)
    if response.status_code == 401:
        print("the API didn't accept the key, run the setup command in the README")
        return
    response.raise_for_status()
    devices = response.json()
    print(f"{time.strftime('%H:%M:%S')} checking {len(devices)} device(s)")

    # Check them all at once, otherwise one dead device holds up the rest
    for job in [pool.submit(check_device, api, headers, d) for d in devices]:
        try:
            job.result()
        except requests.RequestException as e:
            print(f"  couldn't save a result: {e}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--api", default=os.environ.get("MONITOR_API", "http://localhost:5080"))
    parser.add_argument("--every", type=int, default=30, help="seconds between rounds")
    parser.add_argument("--once", action="store_true", help="do one round and stop")
    args = parser.parse_args()

    with ThreadPoolExecutor(max_workers=20) as pool:
        while True:
            try:
                run_once(args.api, pool)
            except requests.RequestException as e:
                print(f"can't reach the API: {e}")
            if args.once:
                break
            time.sleep(args.every)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("stopped")
