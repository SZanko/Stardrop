#!/bin/sh
# Tests .githooks/pre-commit against throwaway repositories with a stub `dotnet`.
#
# Run from anywhere:  sh .githooks/tests/pre-commit.test.sh
# Output: one "ok - <case>" / "not ok - <case>" line per case and a final
# "# <n> passed, <m> failed" line. Exits 1 when any case fails.
#
# The stub dotnet logs "<cwd>|<arguments>" to $STUB_DOTNET_LOG. Called with
# --version it exits with $STUB_DOTNET_VERSION_EXIT (default 0; when non-zero it
# imitates the host's global.json refusal). Any other call exits with
# $STUB_DOTNET_EXIT (default 0). core.hooksPath is only ever set inside the
# throwaway repositories created here, never in the real checkout.
set -eu

script_dir=$(cd "$(dirname "$0")" && pwd)
hook_src="$script_dir/../pre-commit"

pass=0
fail=0

report() {
    # report <ok|not ok> <case> [detail]
    if [ "$1" = "ok" ]; then
        pass=$((pass + 1))
        echo "ok - $2"
    else
        fail=$((fail + 1))
        echo "not ok - $2${3:+ ($3)}"
    fi
}

finish() {
    echo "# $pass passed, $fail failed"
    if [ "$fail" -gt 0 ]; then
        exit 1
    fi
    exit 0
}

if [ ! -f "$hook_src" ]; then
    report "not ok" hook_present "missing $hook_src"
    finish
fi

work=$(mktemp -d "${TMPDIR:-/tmp}/precommit-test.XXXXXX")
trap 'rm -rf "$work"' EXIT
trap 'exit 1' INT TERM

# Resolve the tools we need before PATH is manipulated.
GIT=$(command -v git)
base_path=$PATH

# Isolate git from the user's configuration.
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX || true
HOME="$work/home"
mkdir -p "$HOME"
GIT_CONFIG_NOSYSTEM=1
GIT_CONFIG_GLOBAL="$work/gitconfig"
printf '[user]\n\tname = Hook Test\n\temail = hook-test@example.invalid\n[commit]\n\tgpgsign = false\n[init]\n\tdefaultBranch = main\n' > "$GIT_CONFIG_GLOBAL"
export HOME GIT_CONFIG_NOSYSTEM GIT_CONFIG_GLOBAL

# Stub dotnet.
stub_dir="$work/stub"
mkdir -p "$stub_dir"
cat > "$stub_dir/dotnet" <<'STUB'
#!/bin/sh
printf '%s|%s\n' "$(pwd -P)" "$*" >> "$STUB_DOTNET_LOG"
if [ "${1:-}" = "--version" ]; then
    ec=${STUB_DOTNET_VERSION_EXIT:-0}
    if [ "$ec" -ne 0 ]; then
        echo "A compatible .NET SDK was not found." >&2
        exit "$ec"
    fi
    echo "8.0.100"
    exit 0
fi
exit "${STUB_DOTNET_EXIT:-0}"
STUB
chmod +x "$stub_dir/dotnet"

# A bin directory with only the tools the hook needs; no dotnet. Trimming PATH
# is not enough on NixOS, where the system bin directory also contains dotnet.
nodotnet_bin="$work/nodotnet"
mkdir -p "$nodotnet_bin"
for tool in git sh tr grep; do
    tool_path=$(command -v "$tool" || true)
    case "$tool_path" in
        /*) ln -s "$tool_path" "$nodotnet_bin/$tool" ;;
        *) echo "cannot resolve $tool to an absolute path" >&2; exit 2 ;;
    esac
done

STUB_DOTNET_LOG="$work/stub.log"
export STUB_DOTNET_LOG

repo=""
case_path=""

# new_repo <name>: fresh repository with the hook enabled and one initial commit.
new_repo() {
    repo="$work/repos/$1"
    mkdir -p "$repo/src" "$repo/.githooks"
    cp "$hook_src" "$repo/.githooks/pre-commit"
    chmod +x "$repo/.githooks/pre-commit"
    (
        cd "$repo"
        "$GIT" init -q
        "$GIT" config core.hooksPath .githooks
        echo seed > README.md
        echo 'class Old {}' > src/Old.cs
        "$GIT" add README.md src/Old.cs .githooks/pre-commit
        "$GIT" commit -q --no-verify -m init
    )
    repo=$(cd "$repo" && pwd -P)
    case_path="$stub_dir:$base_path"
    STUB_DOTNET_EXIT=0
    STUB_DOTNET_VERSION_EXIT=0
    export STUB_DOTNET_EXIT STUB_DOTNET_VERSION_EXIT
    : > "$STUB_DOTNET_LOG"
}

head_of() {
    "$GIT" -C "$repo" rev-parse HEAD
}

# run_commit <dir> <message> [extra git commit args]: sets commit_rc, out_file, err_file.
run_commit() {
    rc_dir=$1
    rc_msg=$2
    shift 2
    out_file="$work/out"
    err_file="$work/err"
    if (cd "$rc_dir" && PATH="$case_path" "$GIT" commit -q -m "$rc_msg" "$@") > "$out_file" 2> "$err_file"; then
        commit_rc=0
    else
        commit_rc=$?
    fi
}

stub_ran_tests() {
    grep -q 'test Stardrop.Tests/Stardrop.Tests.csproj' "$STUB_DOTNET_LOG"
}

# Case helpers ---------------------------------------------------------------

# expect_allowed_without_dotnet <case> <file-to-stage>
expect_allowed_without_dotnet() {
    new_repo "$1"
    mkdir -p "$(dirname "$repo/$2")"
    echo change > "$repo/$2"
    "$GIT" -C "$repo" add "$2"
    before=$(head_of)
    run_commit "$repo" "$1"
    after=$(head_of)
    if [ "$commit_rc" -eq 0 ] && [ "$before" != "$after" ] && [ ! -s "$STUB_DOTNET_LOG" ]; then
        report ok "$1"
    else
        report "not ok" "$1" "rc=$commit_rc, stub log: $(cat "$STUB_DOTNET_LOG")"
    fi
}

# expect_blocked <case> <file-to-stage>: stub fails, commit must be rejected.
expect_blocked() {
    new_repo "$1"
    STUB_DOTNET_EXIT=1
    export STUB_DOTNET_EXIT
    mkdir -p "$(dirname "$repo/$2")"
    echo change > "$repo/$2"
    "$GIT" -C "$repo" add "$2"
    before=$(head_of)
    run_commit "$repo" "$1"
    after=$(head_of)
    if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] && stub_ran_tests; then
        report ok "$1"
    else
        report "not ok" "$1" "rc=$commit_rc, head moved: $([ "$before" = "$after" ] && echo no || echo yes)"
    fi
}

# Cases ----------------------------------------------------------------------

expect_allowed_without_dotnet docs_only README.md
expect_allowed_without_dotnet planning_only .planning/notes.md

# cs_failing: rejected, HEAD unchanged, user told why.
new_repo cs_failing
STUB_DOTNET_EXIT=1
export STUB_DOTNET_EXIT
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo" cs_failing
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] && stub_ran_tests && grep -q 'unit tests failed; commit blocked' "$err_file"; then
    report ok cs_failing
else
    report "not ok" cs_failing "rc=$commit_rc"
fi

# cs_passing: accepted, correct command line.
new_repo cs_passing
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo" cs_passing
after=$(head_of)
if [ "$commit_rc" -eq 0 ] && [ "$before" != "$after" ] \
    && grep -q 'test Stardrop.Tests/Stardrop.Tests.csproj' "$STUB_DOTNET_LOG" \
    && grep -q -e '--filter Category=Unit' "$STUB_DOTNET_LOG"; then
    report ok cs_passing
else
    report "not ok" cs_passing "rc=$commit_rc, stub log: $(cat "$STUB_DOTNET_LOG")"
fi

expect_blocked csproj_failing x.csproj
expect_blocked sln_failing y.sln
expect_blocked props_failing Directory.Build.props
expect_blocked axaml_failing V.axaml

# cs_deleted_failing: a staged deletion of a tracked .cs file still runs the tests.
new_repo cs_deleted_failing
STUB_DOTNET_EXIT=1
export STUB_DOTNET_EXIT
"$GIT" -C "$repo" rm -q src/Old.cs
before=$(head_of)
run_commit "$repo" cs_deleted_failing
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] && stub_ran_tests; then
    report ok cs_deleted_failing
else
    report "not ok" cs_deleted_failing "rc=$commit_rc"
fi

# cs_renamed_away_failing: renaming a tracked .cs file to a non-code extension removes it from
# the build, so the tests must still run (rename detection would hide the .cs side).
new_repo cs_renamed_away_failing
STUB_DOTNET_EXIT=1
export STUB_DOTNET_EXIT
"$GIT" -C "$repo" mv src/Old.cs src/Old.txt
before=$(head_of)
run_commit "$repo" cs_renamed_away_failing
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] && stub_ran_tests; then
    report ok cs_renamed_away_failing
else
    report "not ok" cs_renamed_away_failing "rc=$commit_rc"
fi

# non_ascii_failing: core.quotePath is at its default (quoting on).
new_repo non_ascii_failing
STUB_DOTNET_EXIT=1
export STUB_DOTNET_EXIT
non_ascii_name=$(printf 'src/\303\204.cs')
echo 'class B {}' > "$repo/$non_ascii_name"
"$GIT" -C "$repo" add -- "$non_ascii_name"
before=$(head_of)
run_commit "$repo" non_ascii_failing
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] && stub_ran_tests; then
    report ok non_ascii_failing
else
    report "not ok" non_ascii_failing "rc=$commit_rc"
fi

# dotnet_missing: no dotnet on PATH at all.
new_repo dotnet_missing
case_path="$nodotnet_bin"
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo" dotnet_missing
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] \
    && grep -q 'nix develop' "$err_file" && grep -q -e '--no-verify' "$err_file"; then
    report ok dotnet_missing
else
    report "not ok" dotnet_missing "rc=$commit_rc, stderr: $(cat "$err_file")"
fi

# sdk_unresolved: dotnet exists but cannot resolve the pinned SDK; no test run attempted.
new_repo sdk_unresolved
STUB_DOTNET_VERSION_EXIT=1
STUB_DOTNET_EXIT=0
export STUB_DOTNET_VERSION_EXIT STUB_DOTNET_EXIT
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo" sdk_unresolved
after=$(head_of)
if [ "$commit_rc" -ne 0 ] && [ "$before" = "$after" ] \
    && grep -q 'nix develop' "$err_file" && grep -q -e '--no-verify' "$err_file" \
    && ! grep -q 'test Stardrop.Tests' "$STUB_DOTNET_LOG"; then
    report ok sdk_unresolved
else
    report "not ok" sdk_unresolved "rc=$commit_rc, stderr: $(cat "$err_file")"
fi

# no_verify_bypass: failing tests are bypassed by --no-verify.
new_repo no_verify_bypass
STUB_DOTNET_EXIT=1
export STUB_DOTNET_EXIT
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo" no_verify_bypass --no-verify
after=$(head_of)
if [ "$commit_rc" -eq 0 ] && [ "$before" != "$after" ] && [ ! -s "$STUB_DOTNET_LOG" ]; then
    report ok no_verify_bypass
else
    report "not ok" no_verify_bypass "rc=$commit_rc"
fi

# from_subdirectory: committing from src/ still runs dotnet in the repo root.
new_repo from_subdirectory
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
before=$(head_of)
run_commit "$repo/src" from_subdirectory
after=$(head_of)
if [ "$commit_rc" -eq 0 ] && [ "$before" != "$after" ] \
    && grep -qF "$repo|test Stardrop.Tests/Stardrop.Tests.csproj" "$STUB_DOTNET_LOG"; then
    report ok from_subdirectory
else
    report "not ok" from_subdirectory "rc=$commit_rc, stub log: $(cat "$STUB_DOTNET_LOG")"
fi

# read_only: the hook leaves staged files, unstaged files and the stash list untouched.
new_repo read_only
echo 'class A {}' > "$repo/src/A.cs"
"$GIT" -C "$repo" add src/A.cs
echo more >> "$repo/README.md"
snapshot() {
    {
        "$GIT" -C "$repo" diff --cached --name-only
        echo "--"
        "$GIT" -C "$repo" diff --name-only
        echo "--"
        "$GIT" -C "$repo" stash list
        echo "--"
        "$GIT" -C "$repo" status --porcelain
    }
}
snap_before=$(snapshot)
if (cd "$repo" && PATH="$case_path" ./.githooks/pre-commit) > "$work/out" 2> "$work/err"; then
    hook_rc=0
else
    hook_rc=$?
fi
snap_after=$(snapshot)
if [ "$hook_rc" -eq 0 ] && [ "$snap_before" = "$snap_after" ] && stub_ran_tests; then
    report ok read_only
else
    report "not ok" read_only "rc=$hook_rc"
fi

finish
