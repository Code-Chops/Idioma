#!/usr/bin/env bash
#
# Packs CodeChops.Idioma, and builds a library against that package twice in one compiler server, with an edit inside a
# method body in between, as `dotnet build` builds a project after each edit. The compiler server keeps the generator
# loaded from one build to the next, so what the generator keeps between runs meets the compilation of another build
# there. No test of the generator and no first build shows that. A generator that fails there reports CS8785, which
# fails the build here, and leaves every type it writes missing from each later build of the project.
#
# The SDK of this folder builds the library (global.json here), as in run.sh.
#
# With IDIOMA_PACKED=true, it packs nothing and takes the package that is in artifacts/ already, such as the one run.sh
# packed.

set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"

version="$(cd "$root" && dotnet msbuild src/Idioma/Idioma.csproj -getProperty:Version)"

if [ "${IDIOMA_PACKED:-}" = "true" ]; then
  if [ ! -f "$root/artifacts/CodeChops.Idioma.$version.nupkg" ]; then
    echo "IDIOMA_PACKED is true, but artifacts/ holds no CodeChops.Idioma.$version.nupkg to test." >&2
    exit 1
  fi
else
  (cd "$root" && dotnet pack src/Idioma/Idioma.csproj -c Release -o artifacts -warnaserror)
fi

# The dotnet command takes global.json from the folder it runs in, not from the project's.
cd "$here"

# Written anew under obj/ each time, so the edit changes no file of the repository. The package restored by an earlier
# run has the same version as the one packed now, and would stand in for it.
project="$here/obj/rebuild"
rm -rf "$project" "$here/obj/packages/codechops.idioma"
mkdir -p "$project"

cat > "$project/Rebuild.csproj" <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <!-- CS8785, a generator that failed, too. -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="CodeChops.Idioma" Version="$(IdiomaVersion)" />
  </ItemGroup>

</Project>
EOF

# The sets, with the English wording of Checkout. A wording is a body, so each build declares the same.
write_sets() {
  cat > "$project/ShopLocalization.cs" <<EOF
using CodeChops.Idioma;

[assembly: SupportedLanguages("en", "nl")]

namespace Rebuild;

public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
{
    public string Checkout => "$1";
}

public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
{
    public string Checkout => "Afrekenen";
}

public static class Shop
{
    public static string Caption => ShopLocalization.Checkout;
}
EOF
}

# Through the compiler server, which `dotnet build` uses unless a project says otherwise.
build() {
  dotnet build "$project/Rebuild.csproj" -c Release "-p:IdiomaVersion=$version" -p:UseSharedCompilation=true
}

write_sets "Checkout"
build

write_sets "Pay"
build

echo "Idioma rebuild in one compiler server: OK"
