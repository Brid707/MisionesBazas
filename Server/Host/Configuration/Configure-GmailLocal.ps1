$ErrorActionPreference = 'Stop'
$securityModulePath = Join-Path $PSHOME 'Modules/Microsoft.PowerShell.Security/Microsoft.PowerShell.Security.psd1'
Import-Module -Name $securityModulePath -ErrorAction Stop
Add-Type -AssemblyName System.Security
$configurationDirectory = Join-Path (
    [Environment]::GetFolderPath('LocalApplicationData')
) 'MisionesBazas/Server/Configuration'
New-Item -ItemType Directory -Path $configurationDirectory -Force | Out-Null
$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
$accessControl = Get-Acl -LiteralPath $configurationDirectory
$accessControl.SetAccessRuleProtection($true, $false)
$rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
    $identity, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'
)
$accessControl.SetAccessRule($rule)
Set-Acl -LiteralPath $configurationDirectory -AclObject $accessControl
$senderInput = Read-Host 'Cuenta Gmail que enviara los mensajes'
$sender = New-Object System.Net.Mail.MailAddress($senderInput)
$secret = Read-Host 'Contrasena de aplicacion de Google (entrada oculta)' -AsSecureString
$secretPointer = [IntPtr]::Zero
$secretBytes = $null
try
{
    $secretPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
    $applicationPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($secretPointer).Replace(' ', '')
    if ([string]::IsNullOrWhiteSpace($applicationPassword))
    {
        throw [System.ArgumentException]::new('La credencial no puede estar vacia.')
    }
    $secretBytes = [Text.Encoding]::UTF8.GetBytes($applicationPassword)
    $protectedBytes = [Security.Cryptography.ProtectedData]::Protect(
        $secretBytes, $null, [Security.Cryptography.DataProtectionScope]::CurrentUser
    )
    [IO.File]::WriteAllBytes((Join-Path $configurationDirectory 'smtp-secret.bin'), $protectedBytes)
    $document = New-Object System.Xml.XmlDocument
    $root = $document.CreateElement('smtp')
    $root.SetAttribute('username', $sender.Address)
    $root.SetAttribute('senderAddress', $sender.Address)
    [void]$document.AppendChild($root)
    $document.Save((Join-Path $configurationDirectory 'smtp.config'))
    Write-Host 'Configuracion guardada fuera del repositorio y protegida para esta cuenta de Windows.'
    Write-Host 'Reinicia el servidor. El envio real todavia debe comprobarse con una cuenta de prueba.'
}
finally
{
    if ($secretPointer -ne [IntPtr]::Zero)
    {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($secretPointer)
    }
    if ($null -ne $secretBytes)
    {
        [Array]::Clear($secretBytes, 0, $secretBytes.Length)
    }
    $applicationPassword = $null
    $secret.Dispose()
}
