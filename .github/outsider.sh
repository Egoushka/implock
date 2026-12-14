#!/usr/bin/env bash
# Clean-install check: installs the latest published implock the way a stranger would and runs it once.
# Needs curl; installs a .NET 10 SDK when none is on PATH. Nothing from a repo checkout is used. GH_TOKEN, when set, only lifts the API rate limit.
set -euo pipefail

repo="Egoushka/implock"
package="Implock.Cli"

fail() { echo "OUTSIDER-FAIL: $*" >&2; exit 1; }
need() { command -v "$1" >/dev/null 2>&1 || fail "'$1' is not on PATH; a stranger needs it to install implock"; }

need curl
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# A stranger's machine may have no .NET: install the SDK the README asks for into the temp directory.
if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks 2>/dev/null | grep -q '^1[0-9]\.'; then
  echo "== install the .NET 10 SDK"
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$work/dotnet-install.sh" || fail "could not download dotnet-install.sh"
  DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 bash "$work/dotnet-install.sh" --channel 10.0 --install-dir "$work/dotnet" >/dev/null || fail "dotnet-install.sh failed"
  export DOTNET_ROOT="$work/dotnet" PATH="$work/dotnet:$PATH" DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
fi

auth=()
if [ -n "${GH_TOKEN:-}" ]; then auth=(-H "Authorization: Bearer ${GH_TOKEN}"); fi

release_json="$work/release.json"
status="$(curl -sSL ${auth[@]+"${auth[@]}"} -H "Accept: application/vnd.github+json" -o "$release_json" -w '%{http_code}' \
  "https://api.github.com/repos/${repo}/releases/latest")" || fail "cannot reach the GitHub releases API"
[ "$status" = "200" ] || fail "no published release for ${repo} (releases API answered ${status}); nothing to install"

tag="$(grep -m1 '"tag_name"' "$release_json" | sed -E 's/.*"tag_name"[[:space:]]*:[[:space:]]*"([^"]+)".*/\1/')"
[ -n "$tag" ] || fail "the latest release has no tag"
version="${tag#v}"
echo "latest release: ${tag}"

tools="$work/tools"
installed=0

# 1. the package from nuget.org, at the version the release names
if dotnet tool install --tool-path "$tools" "$package" --version "$version" >"$work/nuget.log" 2>&1; then
  echo "installed ${package} ${version} from nuget.org"
  installed=1
fi

# 2. the package attached to the GitHub release
if [ "$installed" = 0 ]; then
  asset_url="$(grep -o '"browser_download_url"[[:space:]]*:[[:space:]]*"[^"]*\.nupkg"' "$release_json" | head -n1 | sed -E 's/.*"(https:[^"]*)"/\1/')"
  [ -n "$asset_url" ] || fail "${package} ${version} is not on nuget.org and release ${tag} has no .nupkg asset"
  mkdir -p "$work/feed"
  curl -fsSL -o "$work/feed/$(basename "$asset_url")" "$asset_url" || fail "cannot download ${asset_url}"
  dotnet tool install --tool-path "$tools" "$package" --version "$version" --add-source "$work/feed" >"$work/asset.log" 2>&1 \
    || { cat "$work/asset.log" >&2; fail "cannot install the release asset"; }
  echo "installed ${package} ${version} from the release asset"
fi

implock="$tools/implock"
"$implock" --version

# first run: a spec, a scripted stand-in for the model, then generate and check
project="$work/hello"
mkdir -p "$project"
cat >"$project/Text.cs" <<'CS'
namespace Demo;

public static partial class Text
{
    /// <summary>Returns the text reversed.</summary>
    [Implock.Implement("reverses: Reverse(\"abc\") == \"cba\"")]
    public static partial string Reverse(string input);
}
CS
cat >"$work/model.sh" <<'SH'
cat >/dev/null
echo 'var chars = input.ToCharArray();'
echo 'System.Array.Reverse(chars);'
echo 'return new string(chars);'
SH
"$implock" generate "$project" --model "sh $work/model.sh"
test -s "$project/implement.lock" || fail "generate wrote no implement.lock"
"$implock" check "$project"

# a stranger may not have `claude`: doctor checks the model command, so give it the scripted stand-in used above
IMPLOCK_MODEL="sh $work/model.sh" "$implock" doctor
echo "OUTSIDER-OK: implock ${version}"
