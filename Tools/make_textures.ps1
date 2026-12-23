$root = Split-Path -Parent $PSScriptRoot
$src = [IO.File]::ReadAllText("$PSScriptRoot\TexGen.cs", [Text.Encoding]::UTF8)
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
[TexGen]::Run("$root\Assets\Art\Textures", "$root\Assets\Resources\MPLUSRounded1c-ExtraBold.ttf")
"{0} textures" -f (Get-ChildItem "$root\Assets\Art\Textures" -Filter *.png).Count
