# Builds Clearo for macOS on Windows and zips it, for trying it on a Mac without the .NET SDK or Node.
# Each processor gets its own zip holding Clearo.app and run.sh, which checks the Mac, signs the app
# ad hoc and opens it (codesign and the executable bits cannot be set from Windows).
#
# Usage: powershell -File build/macos/package.ps1 [-Arch arm64,x64] [-SkipUi]
# Output: dist/Clearo-macOS-arm64.zip (Apple silicon) and dist/Clearo-macOS-x64.zip (Intel)
#         ->  on the Mac: unzip, cd Clearo-macOS, bash run.sh
param(
    [string[]]$Arch = @('arm64', 'x64'),
    [switch]$SkipUi
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath("$PSScriptRoot\..\..")
$utf8 = New-Object System.Text.UTF8Encoding $false
$csproj = [IO.File]::ReadAllText("$root\src\DevSweep.Mac\DevSweep.Mac.csproj")
$version = [regex]::Match($csproj, '<Version>(.*?)</Version>').Groups[1].Value

$dist = Join-Path $root 'dist'
$pkg = Join-Path $dist 'Clearo-macOS'
$work = Join-Path $dist '.work'
# The older single zip held both builds; it is replaced by one zip per processor.
foreach ($p in $pkg, $work, (Join-Path $dist 'Clearo-macOS.zip')) { if (Test-Path $p) { Remove-Item $p -Recurse -Force } }
New-Item -ItemType Directory -Force $work | Out-Null

if (-not $SkipUi) {
    Write-Output '==> Arayüz derleniyor'
    Push-Location "$root\ui"
    try { npm run build | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'npm run build başarısız' } } finally { Pop-Location }
}
$wwwroot = "$root\src\DevSweep.App\wwwroot"
if (-not (Test-Path "$wwwroot\index.html")) { throw "Arayüz build'i yok: $wwwroot" }

# .icns with PNG entries (ic07 128, ic08 256, ic09 512, ic10 1024), resized from the 1024 px icon.
function New-Icns([string]$source, [string]$target) {
    $src = [System.Drawing.Image]::FromFile($source)
    $entries = foreach ($e in @(@('ic07', 128), @('ic08', 256), @('ic09', 512), @('ic10', 1024))) {
        $bmp = New-Object System.Drawing.Bitmap $e[1], $e[1]
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
        $g.DrawImage($src, 0, 0, $e[1], $e[1]); $g.Dispose()
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
        , @($e[0], $ms.ToArray())
    }
    $src.Dispose()
    function BE([int]$n) { $b = [BitConverter]::GetBytes([uint32]$n); [Array]::Reverse($b); , $b }
    $out = New-Object System.IO.MemoryStream
    $total = 8 + ($entries | ForEach-Object { 8 + $_[1].Length } | Measure-Object -Sum).Sum
    $out.Write([Text.Encoding]::ASCII.GetBytes('icns'), 0, 4); $out.Write((BE $total), 0, 4)
    foreach ($e in $entries) {
        $out.Write([Text.Encoding]::ASCII.GetBytes($e[0]), 0, 4); $out.Write((BE (8 + $e[1].Length)), 0, 4)
        $out.Write($e[1], 0, $e[1].Length)
    }
    [IO.File]::WriteAllBytes($target, $out.ToArray())
}

# Mach-O CPU types, and the Info.plist keys that keep a single-processor build on its processor.
# LSRequiresNativeExecution stops macOS from ever starting the Apple silicon build under Rosetta.
$cpuType = @{ arm64 = 0x0100000C; x64 = 0x01000007 }
$archKeys = @{
    arm64 = '<key>LSArchitecturePriority</key><array><string>arm64</string></array>' + "`n  " + '<key>LSRequiresNativeExecution</key><true/>'
    x64   = '<key>LSArchitecturePriority</key><array><string>x86_64</string></array>'
}

# Photino.Native.dylib ships as a universal file (Intel and Apple silicon). Keeping only the slice for
# this build means the app holds no code for the other processor, so macOS never labels it Intel.
function Select-MachOSlice([string]$path, [long]$cpu) {
    $bytes = [IO.File]::ReadAllBytes($path)
    # Big-endian 32-bit value, read as a long so 0xCAFEBABE stays positive.
    function BE([int]$at) { ([long]$bytes[$at] -shl 24) -bor ([long]$bytes[$at + 1] -shl 16) -bor ([long]$bytes[$at + 2] -shl 8) -bor [long]$bytes[$at + 3] }
    if ($bytes.Length -lt 8 -or (BE 0) -ne [long]3405691582) { return $false }
    $count = BE 4
    if ($count -lt 1 -or $count -gt 8) { return $false }
    for ($i = 0; $i -lt $count; $i++) {
        $at = 8 + $i * 20
        if ((BE $at) -eq $cpu) {
            $offset = [int](BE ($at + 8)); $size = [int](BE ($at + 12))
            $slice = New-Object byte[] $size
            [Array]::Copy($bytes, $offset, $slice, 0, $size)
            [IO.File]::WriteAllBytes($path, $slice)
            return $true
        }
    }
    throw "$path içinde istenen işlemci için kod yok"
}

$readme = @"
Clearo $version - macOS deneme paketi (@NAME@)

1. Bu klasörü Finder'da ana klasörüne (Ev) taşı. İndirilenler, Masaüstü ve Belgeler
   macOS'un korumalı klasörleridir; Terminal'e izin verilmemişse betik okunamaz.
2. Terminal'de klasöre gir:     cd ~/Clearo-macOS
3. Çalıştır:                    bash run.sh

run.sh paketin bu Mac'e uyduğunu kontrol eder, uygulamayı bu Mac için ad-hoc imzalar
ve Clearo'yu açar. Açılmazsa hata çıktısını görmek için: bash run.sh --terminal
"@

$zips = @()
foreach ($a in $Arch) {
    if (-not $cpuType.ContainsKey($a)) { throw "Bilinmeyen mimari: $a (arm64 ya da x64)" }
    $rid = "osx-$a"
    Write-Output "==> .NET yayınlanıyor ($rid)"
    $pub = Join-Path $work $rid
    dotnet publish "$root\src\DevSweep.Mac\DevSweep.Mac.csproj" -c Release -r $rid --self-contained true `
        -p:SkipUiBuild=true -p:UseAppHost=true -o $pub --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish başarısız ($rid)" }

    if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
    $app = Join-Path $pkg 'Clearo.app'
    $macos = Join-Path $app 'Contents\MacOS'
    $res = Join-Path $app 'Contents\Resources'
    New-Item -ItemType Directory -Force $macos, $res | Out-Null
    Copy-Item "$pub\*" $macos -Recurse -Force
    # The UI is data, so it lives in Resources (code signing expects only code in MacOS).
    Remove-Item "$macos\wwwroot" -Recurse -Force -ErrorAction SilentlyContinue
    Copy-Item $wwwroot (Join-Path $res 'wwwroot') -Recurse
    Get-ChildItem $macos -Filter '*.pdb' | Remove-Item -Force
    Get-ChildItem $macos -Filter '*.dylib' | ForEach-Object { [void](Select-MachOSlice $_.FullName $cpuType[$a]) }
    $plist = [IO.File]::ReadAllText("$PSScriptRoot\Info.plist").Replace('@VERSION@', $version).Replace('<!--@ARCH@-->', $archKeys[$a])
    [IO.File]::WriteAllText((Join-Path $app 'Contents\Info.plist'), $plist, $utf8)
    New-Icns "$PSScriptRoot\clearo-1024.png" (Join-Path $res 'Clearo.icns')

    # run.sh must keep LF line endings to run under bash.
    $run = [IO.File]::ReadAllText("$PSScriptRoot\run.sh").Replace("`r`n", "`n").Replace('@ARCH@', $a)
    [IO.File]::WriteAllText((Join-Path $pkg 'run.sh'), $run, $utf8)
    $name = if ($a -eq 'arm64') { 'Apple silicon: M1 ve sonrası' } else { 'Intel işlemcili Mac' }
    [IO.File]::WriteAllText((Join-Path $pkg 'BENIOKU.txt'), $readme.Replace('@NAME@', $name).Replace("`r`n", "`n"), $utf8)

    Write-Output "==> Zip oluşturuluyor ($a)"
    $zipName = "Clearo-macOS-$a.zip"
    $zip = Join-Path $dist $zipName
    if (Test-Path $zip) { Remove-Item $zip -Force }
    # bsdtar writes zip entries with / separators, which macOS needs (Compress-Archive in PowerShell 5.1 does not).
    Push-Location $dist
    try { tar -a -c -f $zipName 'Clearo-macOS'; if ($LASTEXITCODE -ne 0) { throw 'zip oluşturulamadı' } } finally { Pop-Location }
    Remove-Item $pkg -Recurse -Force
    $zips += $zip
}

Remove-Item $work -Recurse -Force
foreach ($z in $zips) { Write-Output ("Hazır: $z ({0} MB)" -f [Math]::Round((Get-Item $z).Length / 1MB, 1)) }
