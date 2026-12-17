param([switch] $Window)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not (Test-Path .\Sekret.exe)) { & .\build.ps1 }
    $target = Join-Path $PWD 'Sekret.exe'
    $result = 'test-' + [Guid]::NewGuid().ToString('N') + '.xml'
    $test = Start-Process $target -WindowStyle Hidden -ArgumentList '--test',$result -Wait -PassThru
    if ($test.ExitCode -ne 0) { throw "Tests failed. Read $result and Sekret-test-error.txt" }
    $data = [xml](Get-Content $result -Raw -Encoding UTF8)
    $cases = @($data.testsuites.testsuite.testcase)
    if ($cases.Count -ne 9 -or @($data.SelectNodes('//failure | //error')).Count) { throw "Unexpected result in $result" }
    $cases | ForEach-Object { Write-Output ("PASS " + $_.name) }
    if ($Window) {
        $smoke = 'window-' + [Guid]::NewGuid().ToString('N') + '.txt'
        $check = Start-Process $target -WindowStyle Hidden -ArgumentList '--smoke',$smoke -Wait -PassThru
        if ($check.ExitCode -ne 0 -or (Get-Content $smoke -TotalCount 1) -ne 'PASS') { throw 'Window check failed' }
        Get-Content $smoke
    }
} finally { Pop-Location }
