import argparse
import time
from concurrent.futures import ThreadPoolExecutor

import requests

from checks import CHECKS


def check_device(api, device):
    check = CHECKS.get(device["checkType"])
    if check is None:
        print(f"  {device['name']}: don't know how to do a {device['checkType']} check")
        return

    success, ms, error = check(device["target"])
    print(f"  {device['name']}: {f'ok, {ms} ms' if success else f'FAILED, {error}'}")

    response = requests.post(f"{api}/api/results", timeout=10, json={
        "deviceId": device["id"],
        "success": success,
        "responseMs": ms,
        "error": error,
    })
    # 404 = someone removed the device while we were checking it
    if response.status_code != 404:
        response.raise_for_status()


def run_once(api, pool):
    response = requests.get(f"{api}/api/devices", timeout=10)
    response.raise_for_status()
    devices = response.json()
    print(f"{time.strftime('%H:%M:%S')} checking {len(devices)} device(s)")

    # Check them all at once, otherwise one dead device holds up the rest
    for job in [pool.submit(check_device, api, d) for d in devices]:
        try:
            job.result()
        except requests.RequestException as e:
            print(f"  couldn't save a result: {e}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--api", default="http://localhost:5080")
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
