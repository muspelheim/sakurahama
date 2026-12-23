#!/bin/sh
# Formats every script. Uses the compiler that comes with Unity, nothing to install.
set -e; cd "$(dirname "$0")/.."; U="C:/Program Files/Unity 6000.3.12f1/Editor/Data"; T=Library/Tidy; mkdir -p $T
D="$U/NetCoreRuntime/dotnet.exe"; N="$(ls -d "$U/NetCoreRuntime/shared/Microsoft.NETCore.App/"*)"; C="$U/DotNetSdkRoslyn"
if [ ! -f $T/Tidy.dll ] || [ Tools/format/Tidy.cs -nt $T/Tidy.dll ]; then
  { echo "-nologo -out:$T/Tidy.dll -nowarn:CS1701,CS1702"; for r in "$N"/System*.dll "$N"/Microsoft.*.dll "$N"/mscorlib.dll "$N"/netstandard.dll "$C"/Microsoft.CodeAnalysis.dll "$C"/Microsoft.CodeAnalysis.CSharp.dll; do case "$r" in *Native*|*VisualBasic*|*Microsoft.DiaSym*) ;; *) echo "-r:\"$r\"";; esac; done; echo Tools/format/Tidy.cs; } > $T/a.rsp
  "$D" "$C/csc.dll" @$T/a.rsp </dev/null; cp "$C/Microsoft.CodeAnalysis.dll" "$C/Microsoft.CodeAnalysis.CSharp.dll" "$C/System.Collections.Immutable.dll" "$C/System.Reflection.Metadata.dll" $T/ 2>/dev/null || true; cp "$C/csc.runtimeconfig.json" $T/Tidy.runtimeconfig.json
fi
if [ $# -gt 0 ]; then "$D" $T/Tidy.dll "$@" </dev/null; else find Assets/Scripts Assets/Editor -name "*.cs" -print0 > $T/list; xargs -0 -a $T/list "$D" $T/Tidy.dll; fi
