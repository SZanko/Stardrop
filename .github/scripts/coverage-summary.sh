#!/bin/sh
# Writes a report-only coverage summary for the GitHub job summary (Phase 1: never gates).
# Usage: coverage-summary.sh <cobertura-path> <report-dir>
set -u

if [ "$#" -ne 2 ]; then
    echo "usage: coverage-summary.sh <cobertura-path> <report-dir>" >&2
    exit 2
fi

cobertura="$1"
report_dir="$2"
summary="${GITHUB_STEP_SUMMARY:-/dev/stdout}"
heading="### Coverage (scope: Models, Utilities, ViewModels, Services)"

if [ ! -f "$cobertura" ]; then
    {
        echo "$heading"
        echo ""
        echo "No Cobertura file was produced at \`$cobertura\`. coverlet.msbuild writes none when a test fails; see the test-results artifact (TRX) for the failing tests."
    } >> "$summary"
    exit 0
fi

lines_covered=$(grep -o 'lines-covered="[0-9]*"' "$cobertura" | head -1 | grep -o '[0-9][0-9]*')
lines_valid=$(grep -o 'lines-valid="[0-9]*"' "$cobertura" | head -1 | grep -o '[0-9][0-9]*')

if [ "${lines_covered:-0}" = "0" ] || [ "${lines_valid:-0}" = "0" ]; then
    echo "::warning::Coverage report has 0 covered or 0 valid lines (covered=${lines_covered:-0}, valid=${lines_valid:-0}). Instrumentation may have failed or the scope matched nothing."
fi

if ! dotnet tool restore --tool-manifest .config/dotnet-tools.json; then
    echo "::warning::ReportGenerator tool restore failed; coverage summary skipped."
    exit 0
fi

if ! dotnet reportgenerator "-reports:$cobertura" "-targetdir:$report_dir" "-reporttypes:MarkdownSummaryGithub;TextSummary"; then
    echo "::warning::ReportGenerator failed; coverage summary skipped."
    exit 0
fi

{
    echo "$heading"
    echo ""
    if [ -f "$report_dir/SummaryGithub.md" ]; then
        cat "$report_dir/SummaryGithub.md"
    else
        echo "ReportGenerator produced no SummaryGithub.md."
    fi
} >> "$summary"
exit 0
