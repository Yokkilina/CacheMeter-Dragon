$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$exe = Join-Path $root 'dist\CacheMeter-Dragon-v1.1.1.exe'
$old = $env:CODEX_HOME
$demo = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$logs = New-Item -ItemType Directory -Path (Join-Path $demo sessions) -Force
$env:CODEX_HOME = $demo
$file = Join-Path $logs.FullName 'rollout-2026-01-01T00-00-00-abcdef01-0000-4000-8000-000000000001.jsonl'
Push-Location $demo
try {
    $now = [DateTimeOffset]::Now
    $sum = 0
    $i = 0
    foreach($pct in 32,55,65,72,45,83,81,89,76,71,86,94,93,95,62,91,94,89,96,98) {
        $sum += $pct * 100
        $i++
        $info = @{
            total_token_usage = @{input_tokens=10000*$i;cached_input_tokens=$sum}
            last_token_usage = @{input_tokens=10000;cached_input_tokens=$pct*100}
        }
        $limits = @{
            limit_id='codex'
            primary=@{window_minutes=300;used_percent=24;resets_at=$now.AddHours(3).ToUnixTimeSeconds()}
            secondary=@{window_minutes=10080;used_percent=58;resets_at=$now.AddDays(4).ToUnixTimeSeconds()}
        }
        @{type='event_msg';timestamp=$now.AddMinutes($i-20).ToString('o');payload=@{type='token_count';info=$info;rate_limits=$limits}} |
            ConvertTo-Json -Depth 8 -Compress | Add-Content $file -Encoding utf8
    }
    foreach($mode in 'full','mini'){
        $params = if($mode -eq 'full'){'--test'}else{'--test mini'}
        $p = Start-Process -FilePath $exe -ArgumentList $params -WindowStyle Hidden -PassThru -Wait
        if($p.ExitCode -ne 0){throw 'Rendering failed'}
        $expected = '{0:F2}% {1:F2}% 76% 42%' -f ($sum/($i*100)),98
        if((Get-Content check.txt -Raw) -ne $expected){throw ("Expected $expected got "+(Get-Content check.txt))}
        Write-Output "$mode $expected"
    }
    Copy-Item preview.png,mini.png -Destination (Join-Path $root docs) -Force
} finally {
    Pop-Location
    $env:CODEX_HOME=$old
    foreach($name in 'preview.png','mini.png','check.txt'){
        $item=Join-Path $demo $name
        if(Test-Path -LiteralPath $item){Remove-Item -LiteralPath $item}
    }
    if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    if(!(Get-ChildItem $logs.FullName -Force)){Remove-Item -LiteralPath $logs.FullName}
    if(!(Get-ChildItem $demo -Force)){Remove-Item -LiteralPath $demo}
}


