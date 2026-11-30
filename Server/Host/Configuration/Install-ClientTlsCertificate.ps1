param(
    [string]$PackageDirectory = ''
)

$ErrorActionPreference = 'Stop'

$rootSubject = 'CN=TrickTakingMissionsRootCA'
$clientSubject = 'CN=TrickTakingMissionsClient'

if ([string]::IsNullOrWhiteSpace($PackageDirectory))
{
    $PackageDirectory = Read-Host 'Carpeta donde copiaste TrickTakingMissionsRootCA.cer y TrickTakingMissionsClient.pfx'
}

$rootCerPath = Join-Path $PackageDirectory 'TrickTakingMissionsRootCA.cer'
$clientPfxPath = Join-Path $PackageDirectory 'TrickTakingMissionsClient.pfx'

if (-not (Test-Path -LiteralPath $rootCerPath))
{
    throw "No se encontro el archivo de CA publica: $rootCerPath"
}

if (-not (Test-Path -LiteralPath $clientPfxPath))
{
    throw "No se encontro el certificado de cliente: $clientPfxPath"
}

function Remove-ExistingCertificates
{
    param(
        [string]$StorePath,
        [string]$SubjectName
    )

    Get-ChildItem -Path $StorePath |
        Where-Object { $_.Subject -eq $SubjectName } |
        ForEach-Object { Remove-Item -LiteralPath $_.PSPath -Force }
}

Write-Host 'Limpiando certificados anteriores del cliente en CurrentUser...'
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\My' -SubjectName $clientSubject
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\Root' -SubjectName $rootSubject

Write-Host 'Instalando CA raiz publica en CurrentUser\Root (acepta el aviso de Windows si aparece)...'
Import-Certificate -FilePath $rootCerPath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null

$pfxPassword = Read-Host 'Contrasena de TrickTakingMissionsClient.pfx' -AsSecureString
Write-Host 'Instalando certificado de cliente en CurrentUser\My...'
$imported = Import-PfxCertificate `
    -FilePath $clientPfxPath `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -Password $pfxPassword

Write-Host ''
Write-Host 'Certificados del cliente instalados correctamente.'
Write-Host "  Cliente: $($imported.Thumbprint)"
Write-Host 'Asegurate de que View.exe.config apunte a la IP del servidor (puerto 8090) y reinicia View.exe.'
