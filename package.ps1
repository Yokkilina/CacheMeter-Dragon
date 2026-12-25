param([string]$Compiler = 'ISCC.exe')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Test-Path ChineseSimplified.isl)) {
    Invoke-WebRequest 'https://raw.githubusercontent.com/jrsoftware/issrc/is-6_7_4/Files/Languages/Unofficial/ChineseSimplified.isl' -OutFile ChineseSimplified.isl
}
if ((Get-FileHash ChineseSimplified.isl).Hash -ne '7D544B9BB1D142CFA11F2E5D3CC8ABE2E55F8E066C5124E3772675AA236E1278') { throw 'Translation checksum mismatch' }
& $Compiler setup.iss
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }
Get-FileHash dist/CacheMeter-Dragon-v1.1.1.exe,dist/CacheMeter-Dragon-Setup-v1.1.1.exe |
    ForEach-Object { $_.Hash.ToLowerInvariant() + '  ' + (Split-Path $_.Path -Leaf) } |
    Set-Content dist/SHA256SUMS.txt -Encoding ascii
