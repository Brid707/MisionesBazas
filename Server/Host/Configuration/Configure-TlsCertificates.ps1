param(
    [string[]]$AdditionalSanEntries = @(),
    [switch]$ExportClientPackage
)

$ErrorActionPreference = 'Stop'

$rootSubject = 'CN=TrickTakingMissionsRootCA'
$serverSubject = 'CN=TrickTakingMissionsServer'
$clientSubject = 'CN=TrickTakingMissionsClient'
$exportDirectory = Join-Path (
    [Environment]::GetFolderPath('LocalApplicationData')
) 'MisionesBazas/Server/Configuration/TlsExport'

New-Item -ItemType Directory -Path $exportDirectory -Force | Out-Null
$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
$accessControl = Get-Acl -LiteralPath $exportDirectory
$accessControl.SetAccessRuleProtection($true, $false)
$rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
    $identity, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'
)
$accessControl.SetAccessRule($rule)
Set-Acl -LiteralPath $exportDirectory -AclObject $accessControl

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

if ($AdditionalSanEntries.Count -eq 0)
{
    $lanInput = Read-Host 'IP LAN opcional del servidor (deja vacio para solo localhost)'
    if (-not [string]::IsNullOrWhiteSpace($lanInput))
    {
        $AdditionalSanEntries = $lanInput.Split(',') |
            ForEach-Object { $_.Trim() } |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    }
}

# WCF on .NET Framework extracts a single DNS identity claim via
# X509Certificate2.GetNameInfo(X509NameType.DnsName, false), which returns the
# last dNSName SAN entry on Windows. Keep TrickTakingMissionsServer as the sole
# dNSName SAN entry so <identity><dns value="TrickTakingMissionsServer" /> matches
# on localhost and LAN IPs alike.
$sanParts = New-Object System.Collections.Generic.List[string]
$sanParts.Add('dns=TrickTakingMissionsServer')
$sanParts.Add('ipaddress=127.0.0.1')

foreach ($entry in $AdditionalSanEntries)
{
    $parsedIp = $null
    if ([System.Net.IPAddress]::TryParse($entry, [ref]$parsedIp))
    {
        $sanParts.Add("ipaddress=$($parsedIp.IPAddressToString)")
    }
}

Write-Host 'Limpiando certificados anteriores de TrickTakingMissions en CurrentUser...'
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\My' -SubjectName $serverSubject
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\My' -SubjectName $clientSubject
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\My' -SubjectName $rootSubject
Remove-ExistingCertificates -StorePath 'Cert:\CurrentUser\Root' -SubjectName $rootSubject

$expiration = (Get-Date).AddYears(2)

Write-Host 'Generando CA raiz local (TrickTakingMissionsRootCA)...'
$rootCa = New-SelfSignedCertificate `
    -Type Custom `
    -Subject $rootSubject `
    -FriendlyName 'TrickTakingMissions Local Root CA' `
    -KeyUsageProperty Sign `
    -KeyUsage CertSign, CRLSign `
    -KeyAlgorithm RSA `
    -KeyLength 2048 `
    -HashAlgorithm SHA256 `
    -KeyExportPolicy NonExportable `
    -NotAfter $expiration `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @('2.5.29.19={critical}{text}ca=true&pathlength=0')

$rootCerPath = Join-Path $exportDirectory 'TrickTakingMissionsRootCA.cer'
Export-Certificate -Cert $rootCa -FilePath $rootCerPath -Force | Out-Null

Write-Host 'Instalando CA raiz publica en CurrentUser\Root (acepta el aviso de Windows si aparece)...'
Import-Certificate -FilePath $rootCerPath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null

$sanExtension = '2.5.29.17={text}' + ($sanParts -join '&')
Write-Host 'Generando certificado del servidor (TrickTakingMissionsServer)...'
$serverCert = New-SelfSignedCertificate `
    -Type Custom `
    -Subject $serverSubject `
    -FriendlyName 'TrickTakingMissions WCF Server' `
    -Signer $rootCa `
    -KeyUsage DigitalSignature, KeyEncipherment `
    -KeyAlgorithm RSA `
    -KeyLength 2048 `
    -HashAlgorithm SHA256 `
    -KeyExportPolicy NonExportable `
    -NotAfter $expiration `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @(
        '2.5.29.37={text}1.3.6.1.5.5.7.3.1',
        $sanExtension
    )

Write-Host 'Generando certificado de cliente (TrickTakingMissionsClient)...'
$clientCert = New-SelfSignedCertificate `
    -Type Custom `
    -Subject $clientSubject `
    -FriendlyName 'TrickTakingMissions WCF Client' `
    -Signer $rootCa `
    -KeyUsage DigitalSignature `
    -KeyAlgorithm RSA `
    -KeyLength 2048 `
    -HashAlgorithm SHA256 `
    -KeyExportPolicy Exportable `
    -NotAfter $expiration `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.2')

$shouldExport = $ExportClientPackage.IsPresent
if (-not $shouldExport)
{
    $answer = Read-Host 'Exportar paquete para otros equipos cliente en LAN? (s/N)'
    $shouldExport = $answer -match '^(s|si|y|yes)$'
}

if ($shouldExport)
{
    $pfxPassword = Read-Host 'Contrasena temporal para proteger TrickTakingMissionsClient.pfx' -AsSecureString
    $clientPfxPath = Join-Path $exportDirectory 'TrickTakingMissionsClient.pfx'
    Export-PfxCertificate -Cert $clientCert -FilePath $clientPfxPath -Password $pfxPassword -Force | Out-Null
    Write-Host ''
    Write-Host "Paquete para clientes LAN guardado fuera del repositorio en: $exportDirectory"
    Write-Host '  - TrickTakingMissionsRootCA.cer (clave publica de la CA)'
    Write-Host '  - TrickTakingMissionsClient.pfx (certificado de cliente protegido con contrasena)'
    Write-Host 'NUNCA subas archivos .pfx ni .cer al repositorio Git.'
}

Write-Host ''
Write-Host 'Certificados mTLS configurados correctamente para este usuario de Windows.'
Write-Host "  Servidor: $($serverCert.Thumbprint)"
Write-Host "  Cliente : $($clientCert.Thumbprint)"
Write-Host 'Reinicia Host.exe y View.exe para usar el transporte cifrado TLS 1.2.'
