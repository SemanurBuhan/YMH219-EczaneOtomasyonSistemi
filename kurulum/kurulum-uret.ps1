param(
    [string]$PostgreSql = "C:\Projeler\Liganta-kurulum-araclari\postgresql-17.12\pgsql",
    [string]$InnoDerleyici = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    [string]$CalismaKlasoru = "C:\Projeler\Liganta-kurulum",
    [switch]$YalnizcaPostgreSql
)

$ErrorActionPreference = "Stop"
$kok = Split-Path -Parent $PSScriptRoot
$yayin = Join-Path $CalismaKlasoru "yayin"
$pgHedef = Join-Path $CalismaKlasoru "pgsql"

if ((Resolve-Path $kok).Path.TrimEnd('\') -eq $CalismaKlasoru.TrimEnd('\') -or $CalismaKlasoru.StartsWith($kok, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Calisma klasoru reponun disinda olmali."
}
if (-not (Test-Path "$PostgreSql\bin\postgres.exe")) {
    throw "PostgreSQL 17 Windows ikilileri bulunamadi: $PostgreSql. postgresql.org/download/windows sayfasindaki zip paketini acip -PostgreSql ile yolunu verin."
}
$surum = & "$PostgreSql\bin\postgres.exe" --version
if ($surum -notmatch "\) 17\.") {
    throw "PostgreSQL 17 gerekiyor, bulunan: $surum"
}

New-Item -ItemType Directory -Force $CalismaKlasoru | Out-Null
if (Test-Path $pgHedef) { Remove-Item -Recurse -Force $pgHedef }
New-Item -ItemType Directory -Force "$pgHedef\bin", "$pgHedef\lib", "$pgHedef\share" | Out-Null
foreach ($ad in "postgres.exe", "initdb.exe", "pg_ctl.exe") {
    Copy-Item "$PostgreSql\bin\$ad" "$pgHedef\bin"
}
Get-ChildItem "$PostgreSql\bin\*.dll" | Where-Object { $_.Name -notmatch "^(wx|testplug|libcurl|libecpg|libpgtypes)" } | Copy-Item -Destination "$pgHedef\bin"
Copy-Item "$PostgreSql\lib\*.dll" "$pgHedef\lib"
Get-ChildItem "$PostgreSql\share" | Where-Object { $_.Name -notin "locale", "doc", "man" } | Copy-Item -Destination "$pgHedef\share" -Recurse
Copy-Item "$PostgreSql\server_license.txt" $pgHedef

$crt = Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\*\*\VC\Redist\MSVC\*\x64\Microsoft.VC*.CRT" -Directory | Sort-Object FullName | Select-Object -Last 1
if (-not $crt) {
    throw "Visual C++ calisma zamani dosyalari bulunamadi (Visual Studio C++ bileseni)."
}
foreach ($ad in "vcruntime140.dll", "vcruntime140_1.dll", "msvcp140.dll") {
    Copy-Item (Join-Path $crt.FullName $ad) "$pgHedef\bin"
}
if ($YalnizcaPostgreSql) { return }

if (Test-Path $yayin) { Remove-Item -Recurse -Force $yayin }
dotnet publish "$kok\Liganta.UI\Liganta.UI.csproj" -c Release -r win-x64 --self-contained true -p:KuruluSurum=true -p:PublishReadyToRun=true -p:SatelliteResourceLanguages=tr -p:DebugType=none -o $yayin -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "Yayin olusturulamadi." }
Get-ChildItem $yayin -Filter *.pdb | Remove-Item

$dosyaSurumu = ([xml](Get-Content "$kok\Directory.Build.props")).Project.PropertyGroup.Version
& $InnoDerleyici /Qp "/DSurum=$dosyaSurumu" "/DYayin=$yayin" "/DPgsql=$pgHedef" "/DCikti=$CalismaKlasoru" "$PSScriptRoot\liganta.iss"
if ($LASTEXITCODE -ne 0) { throw "Kurulum dosyasi derlenemedi." }
Get-Item (Join-Path $CalismaKlasoru "Liganta-Kurulum-$dosyaSurumu.exe") | Select-Object FullName, @{ n = "MB"; e = { [math]::Round($_.Length / 1MB) } }
