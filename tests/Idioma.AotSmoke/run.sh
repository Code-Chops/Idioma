#!/usr/bin/env bash
#
# Packs CodeChops.Idioma, builds an app of this folder against that package alone with the compiler of .NET SDK 10
# (global.json here), publishes it with NativeAOT, and runs it. What the package says about trimming is then run, and the
# compiler it is said to work with is the one that builds against it, which the build of the repository, on a newer SDK,
# does not show.
#
# Needs the native toolchain of NativeAOT: on Ubuntu, `sudo apt-get install clang zlib1g-dev`. If the published program
# is stopped by the machine, `dotnet run --project AotSmokeApp` from here runs the same checks without NativeAOT.
#
# With IDIOMA_PACKED=true, it packs nothing and takes the package that is in artifacts/ already. The publish workflow
# runs it so on the package it pushes, which another job packed.

set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"

# The repository's own SDK (its global.json) packs; the SDK of this folder builds the app.
version="$(cd "$root" && dotnet msbuild src/Idioma/Idioma.csproj -getProperty:Version)"

if [ "${IDIOMA_PACKED:-}" = "true" ]; then
  if [ ! -f "$root/artifacts/CodeChops.Idioma.$version.nupkg" ]; then
    echo "IDIOMA_PACKED is true, but artifacts/ holds no CodeChops.Idioma.$version.nupkg to test." >&2
    exit 1
  fi
else
  (cd "$root" && dotnet pack src/Idioma/Idioma.csproj -c Release -o artifacts -warnaserror)
fi

cd "$here"
# The package restored by an earlier run has the same version as the one packed now, and would stand in for it.
rm -rf obj/publish obj/packages/codechops.idioma

# What each project kept of that restore goes too. NuGet restores nothing for a project whose packages have the versions
# of its last restore, and keeps the paths it wrote then. A package packed now with its MSBuild files in another folder
# would then give the project none of them, without a word.
find . -name project.assets.json -path '*/obj/*' -not -path './obj/*' -delete
dotnet publish AotSmokeApp/AotSmokeApp.csproj -c Release -o obj/publish "-p:IdiomaVersion=$version"

obj/publish/AotSmokeApp

# An app that gets the package only through the library it references gets the source generator too, so its languages
# register. The app checks that when it runs. It declares them with the MSBuild property SupportedLanguages, so it also
# shows that the package's buildTransitive targets reach it.
dotnet run --project TransitiveApp/TransitiveApp.csproj -c Release "-p:IdiomaVersion=$version"

# A value of the property that a Directory.Build.targets sets, after the package's targets, counts too. The app checks
# that its languages register when it runs.
dotnet run --project LaterProperty/LaterPropertyApp/LaterPropertyApp.csproj -c Release "-p:IdiomaVersion=$version"

# A project that turns off the file the SDK generates with the assembly's version gets no languages from the property,
# and the generators warn about it. Rebuilt, because a project that's up to date reports no warnings.
output="$(dotnet build LaterProperty/NoAssemblyInfoLibrary/NoAssemblyInfoLibrary.csproj -c Release --no-incremental "-p:IdiomaVersion=$version" 2>&1)"

if ! grep -q "warning LOC105: .*because <GenerateAssemblyInfo> is false" <<< "$output"; then
  echo "$output"
  echo "NoAssemblyInfoLibrary got no LOC105 for the property it can't use." >&2
  exit 1
fi

echo "Idioma property without the SDK's generated file smoke test: OK"

# A project on a framework older than the package's gets no assembly from it. Its restore fails and names the frameworks
# the package supports, where a restore that succeeds leaves only errors about types that aren't there.
output="$(dotnet restore OlderFramework/OlderFramework.csproj "-p:IdiomaVersion=$version" 2>&1 || true)"

if ! grep -q "error NU1202: .*CodeChops.Idioma" <<< "$output"; then
  echo "$output"
  echo "OlderFramework restored the package, though it's on a framework the package doesn't support." >&2
  exit 1
fi

echo "Idioma older framework smoke test: OK"
