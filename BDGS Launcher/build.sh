#!/bin/sh
# Builds "BDGS Launcher.exe" 2.0 (.NET Framework 4.5+, window app) with the Mono C# compiler,
# against the real .NET Framework 4.5 reference assemblies (refs/v4.5), so any method Windows lacks is a compile error.
# Windows alternative: C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe with the same -r/-resource/-out arguments.
set -e
cd "$(dirname "$0")"
R=refs/v4.5
mkdir -p "$R"
for d in mscorlib System System.Core System.Windows.Forms System.Drawing; do
  [ -s "$R/$d.dll" ] || curl -sSfL -o "$R/$d.dll" "https://raw.githubusercontent.com/mono/reference-assemblies/master/v4.5/$d.dll"
done
mcs -nostdlib -noconfig -target:winexe -platform:anycpu -optimize+ -win32icon:bdgs.ico \
    -resource:bdgs.ico,bdgs.ico -resource:bdgs_logo.png,bdgs_logo.png \
    -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll -r:$R/System.Windows.Forms.dll -r:$R/System.Drawing.dll \
    -out:"BDGS Launcher.exe" BDGSLauncher.cs
