$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /win32icon:dragon.ico /optimize+ /codepage:65001 /out:dist\CacheMeter-Dragon-v1.1.1.exe /resource:main.xaml,main /resource:dragon.png,dragon /reference:System.Web.Extensions.dll /reference:System.Xaml.dll "/reference:$fx\WPF\WindowsBase.dll" "/reference:$fx\WPF\PresentationCore.dll" "/reference:$fx\WPF\PresentationFramework.dll" Meter.cs
exit $LASTEXITCODE
