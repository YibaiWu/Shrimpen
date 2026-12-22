# Windows x64, .NET Framework 4.8. All runtime assets are embedded in the executable.
[CmdletBinding()]
param([switch]$Test)

$ErrorActionPreference = 'Stop'
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $net 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework compiler is required.'
}
$out = Join-Path $PSScriptRoot 'build'
[void][System.IO.Directory]::CreateDirectory($out)
Push-Location -LiteralPath $PSScriptRoot
try {
    $flags = @('/nologo','/codepage:65001','/unsafe+','/optimize+','/platform:x64',
               '/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll')
    foreach ($name in 'UIAutomationClient','UIAutomationTypes','WindowsBase') {
        $flags += "/reference:$net\WPF\$name.dll"
    }
    $resources = @('birds.pack','photo.pack','chicken.pack','notebook.png')
    $resources += 0..2 | ForEach-Object { "scene$_.png" }
    $resources += 0..11 | ForEach-Object { "p$_.png" }
    foreach ($name in $resources) {
        if (-not (Test-Path -LiteralPath "assets\$name")) { throw "Missing asset: $name" }
        $flags += "/resource:assets\$name,$name"
    }
    $flags += '/resource:assets\shrimp.ico,pet.ico'
    $app = Join-Path $out 'Shrimpen.exe'
    & $compiler @flags /target:winexe /win32icon:assets\shrimp.ico /out:build\Shrimpen.exe 'src\*.cs'
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    $info = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($app)
    if ($info.ProductName -ne 'Shrimpen' -or $info.ProductVersion -notmatch '^\d+\.\d+\.\d+$' -or
        $info.FileVersion -ne "$($info.ProductVersion).0") {
        throw 'The executable is missing its product information or has inconsistent versions.'
    }
    Write-Host "Shrimpen v$($info.ProductVersion) (Windows x64)"
    $check = Start-Process -FilePath $app -WindowStyle Hidden -ArgumentList '--self-test' -WorkingDirectory $out -Wait -PassThru
    if ($check.ExitCode -ne 0) { throw "Self-test failed ($($check.ExitCode))." }
    Write-Host 'Self-test passed for 12 birds and 6 calls.'
    if ($Test) {
        & $compiler @flags /target:exe /out:build\Checks.exe '/define:TESTQUIET,PANEL_TEST' /main:LiveCheck 'src\*.cs' 'tests\*.cs'
        if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
        Push-Location -LiteralPath $out
        try {
            & .\Checks.exe
            if ($LASTEXITCODE -ne 0) { throw "Regression tests failed ($LASTEXITCODE)." }
        } finally { Pop-Location }
    }
    Get-Item -LiteralPath $app | Select-Object FullName, Length
} finally { Pop-Location }
