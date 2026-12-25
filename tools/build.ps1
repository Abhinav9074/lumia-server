$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products '*' -property installationPath
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
$signtool = "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.0.19041.0\x64\signtool.exe"
$packages = Join-Path $root 'AppPackages'
$output = Join-Path $root 'sideload'

& $msbuild (Join-Path $root 'src\LumiaServer\LumiaServer.csproj') /restore /m /verbosity:minimal `
    /p:Configuration=Release /p:Platform=ARM /p:GenerateAppxPackageOnBuild=true `
    /p:UapAppxPackageBuildMode=SideloadOnly /p:AppxBundle=Never `
    /p:AppxPackageSigningEnabled=false "/p:AppxPackageDir=$packages/"
if ($LASTEXITCODE -ne 0) { throw "Build failed: $LASTEXITCODE" }

New-Item -ItemType Directory -Force "$output\Dependencies" | Out-Null
$all = Get-ChildItem $packages -Recurse -Filter *.appx
$app = $all | Where-Object { $_.Name -like 'LumiaServer*' } | Select-Object -First 1
Copy-Item $app.FullName "$output\LumiaServer.appx"
$all | Where-Object { $_.FullName -match '\\Dependencies\\ARM\\' } |
    Copy-Item -Destination "$output\Dependencies"

# Throwaway certificate: the key exists only on this build machine.
$cert = New-SelfSignedCertificate -Type Custom -Subject 'CN=LumiaServer Development' `
    -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
Export-Certificate -Cert $cert -FilePath "$output\LumiaServer.cer" | Out-Null
& $signtool sign /fd SHA256 /sha1 $cert.Thumbprint "$output\LumiaServer.appx"
if ($LASTEXITCODE -ne 0) { throw "Signing failed: $LASTEXITCODE" }
