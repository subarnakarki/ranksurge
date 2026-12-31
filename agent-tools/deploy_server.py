#!/usr/bin/env python3
"""Builds unity/server/Module and puts it on Unity Cloud Code, in the beta environment.

    python agent-tools/deploy_server.py              build, upload, and wait until Unity has read it
    python agent-tools/deploy_server.py --pack-only  build and zip only, to check the size

Needs the .NET 8 SDK and a Unity service account that may edit Cloud Code. Its key goes in UNITY_SERVICE_ACCOUNT as
"key-id:secret", or is added to requests to services.api.unity.com by a proxy. Never put it in the repo or a chat.
"""
import argparse, base64, json, os, re, subprocess, sys, tempfile, time, urllib.error, urllib.request, uuid, zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MODULE = "RanksurgeServer"
ENVIRONMENT = "beta"
API = "https://services.api.unity.com"
MAX_BYTES = 10_000_000  # Cloud Code's limit for one module


def pack(folder: Path) -> Path:
    out = folder / "publish"
    subprocess.run(["dotnet", "publish", str(ROOT / "unity/server/Module"), "-c", "Release", "-r", "linux-x64",
                    "--self-contained", "false", "-p:PublishReadyToRun=true", "-o", str(out), "-v", "quiet", "--nologo"], check=True)
    ccm = folder / f"{MODULE}.ccm"
    with zipfile.ZipFile(ccm, "w", zipfile.ZIP_DEFLATED) as z:
        for f in sorted(out.rglob("*")):
            if f.is_file():
                z.write(f, f.relative_to(out))
    size = ccm.stat().st_size
    print(f"{ccm.name}: {size / 1e6:.2f} MB")
    if size > MAX_BYTES:
        sys.exit("Too big for Cloud Code")
    return ccm


def ask(method, path, body=None, kind=None):
    headers = {"Accept": "application/json"}
    if kind:
        headers["Content-Type"] = kind
    key = os.environ.get("UNITY_SERVICE_ACCOUNT")
    if key:
        headers["Authorization"] = "Basic " + base64.b64encode(key.encode()).decode()
    try:
        with urllib.request.urlopen(urllib.request.Request(API + path, body, headers, method=method), timeout=60) as r:
            text = r.read()
            return r.status, json.loads(text) if text else {}
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode(errors="replace")[:600]


def form(fields, file: Path):
    line = uuid.uuid4().hex
    parts = [f'--{line}\r\nContent-Disposition: form-data; name="{k}"\r\n\r\n{v}\r\n'.encode() for k, v in fields.items()]
    parts.append(f'--{line}\r\nContent-Disposition: form-data; name="file"; filename="{file.name}"\r\n'
                 "Content-Type: application/zip\r\n\r\n".encode() + file.read_bytes() + f"\r\n--{line}--\r\n".encode())
    return b"".join(parts), f"multipart/form-data; boundary={line}"


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--pack-only", action="store_true")
    a = p.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        ccm = pack(Path(tmp))
        if a.pack_only:
            return
        project = re.search(r"cloudProjectId: (\S+)", (ROOT / "unity/ProjectSettings/ProjectSettings.asset").read_text())[1]
        status, got = ask("GET", f"/unity/v1/projects/{project}/environments")
        if status != 200:
            sys.exit(f"Could not list the environments ({status}): {got}")
        env = next((e["id"] for e in got["results"] if e["name"] == ENVIRONMENT), None)
        if not env:
            sys.exit(f"There is no environment called {ENVIRONMENT}, only: {', '.join(e['name'] for e in got['results'])}")
        base = f"/cloud-code/v1/projects/{project}/environments/{env}/modules"
        there, _ = ask("GET", f"{base}/{MODULE}")
        if there not in (200, 404):
            sys.exit(f"Could not look at the module ({there}): {_}")
        if there == 404:
            status, got = ask("POST", base, *form({"name": MODULE, "tags": "{}", "language": "CS"}, ccm))
        else:
            status, got = ask("PATCH", f"{base}/{MODULE}", *form({"tags": "{}"}, ccm))
        if status >= 300:
            sys.exit(f"Upload refused ({status}): {got}")
        for _ in range(12):
            status, got = ask("GET", f"{base}/{MODULE}")
            if status == 200 and (got.get("hasError") or got.get("endpoints")):
                break
            time.sleep(5)
        else:
            sys.exit(f"Uploaded, but Unity has not read it yet ({status}): {got}")
        if got.get("hasError"):
            sys.exit(f"Unity can't run it: {got.get('errorMessage')}")
        print(f"Live in {ENVIRONMENT}: {', '.join(sorted(got['endpoints']))}. The new version can take a minute to answer.")


if __name__ == "__main__":
    main()
