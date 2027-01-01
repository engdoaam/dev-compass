#!/usr/bin/env python3
"""Execute real offline CLI runs; never synthesize terminal output."""
import json, platform, subprocess, time, sys
from pathlib import Path

root = Path(__file__).resolve().parent
qa = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else root / "Verification"
qa.mkdir(parents=True, exist_ok=True)
draft = "DRAFT (offline mock): Use the password reset link on the sign-in page."
ok = "Request canceled by caller."
unavailable = "Service unavailable; please try again later."
cases = [
    ("D01", "success", True, draft, 0, 1),
    ("D02", "recover503", True, draft, 0, 3),
    ("D03", "recover503", False, unavailable, 1, 1),
    ("D04", "rate429", True, draft, 0, 2),
    ("D05", "rate429-budget", True, "Total handler budget expired; no draft.", 1, 1),
    ("D06", "unavailable", True, unavailable, 1, 3),
    ("D07", "timeout", True, ("Attempt timeout; no draft.", "Total handler budget expired; no draft."), 1, (1, 2, 3)),
    ("D08a", "cancel", True, ok, 0, 1),
    ("D08b", "cancel-backoff", True, ok, 0, 1),
    ("D09a", "bad400", True, "AI service returned HTTP 400.", 1, 1),
    ("D09b", "bad401", True, "AI service returned HTTP 401.", 1, 1),
    ("D09c", "bad403", True, "AI service returned HTTP 403.", 1, 1),
    ("D10a", "invalid-json", True, "AI service returned an invalid reply.", 1, 1),
    ("D10b", "empty-text", True, "AI service returned an invalid reply.", 1, 1),
    ("D11a", "rate429-missing", True, draft, 0, 2),
    ("D11b", "rate429-malformed", True, draft, 0, 2),
    ("D11c", "rate429-elapsed", True, draft, 0, 2),
    ("D14a", "transport", True, "Unable to reach AI service.", 1, 1),
    ("D14b", "bad500", True, "AI service returned HTTP 500.", 1, 1),
    ("D14c", "bad408", True, "AI service returned HTTP 408.", 1, 1),
]
sdk = subprocess.check_output(["dotnet", "--version"], cwd=root, text=True).strip()
evidence = []
for check, mode, safe, first_expected, code_expected, n_expected in cases:
    command = ["dotnet", "run", "--project", "DevCompass.EP08", "--no-build", "--no-restore", "--", mode]
    if safe:
        command += ["--replay-safe-mock"]
    start = time.monotonic()
    run = subprocess.run(command, cwd=root, capture_output=True, text=True, timeout=30)
    ms = round((time.monotonic() - start) * 1000, 2)
    lines = run.stdout.strip().splitlines()
    expected_first = first_expected if isinstance(first_expected, tuple) else (first_expected,)
    expected_counts = n_expected if isinstance(n_expected, tuple) else (n_expected,)
    passed = (len(lines) == 2 and lines[0] in expected_first
        and lines[1] in [f"Attempts: {n}" for n in expected_counts]
        and run.returncode == code_expected)
    if check == "D04" and ms < 1000:
        passed = False
    record = {"scene": check, "command": " ".join(command), "stdout": run.stdout.rstrip(),
              "stderr": run.stderr.rstrip(), "exit_code": run.returncode,
              "elapsed_ms_process_wall": ms, "machine": platform.platform(), "sdk": sdk,
              "attempts": int(lines[1].split(": ")[1]) if len(lines)==2 and lines[1].startswith("Attempts: ") else None,
              "status": "PASS" if passed else "FAIL", "log_file": "QA/Engineering/cli-runs.log"}
    evidence.append(record)
    print(record["command"], run.stdout.rstrip(), f"Exit code: {run.returncode}; process wall ms: {ms}; {record['status']}", sep="\n", flush=True)
    if run.stderr:
        print(run.stderr, file=sys.stderr)
    (qa / "execution_evidence.json").write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
print(f"{sum(row['status']=='PASS' for row in evidence)}/{len(evidence)} CLI cases matched", flush=True)
sys.exit(0 if all(row["status"] == "PASS" for row in evidence) else 1)
