# Run once with SSM on the FashionStore IIS server before enabling the CloudFront alias.
# Publish.ps1 switches only the IIS physicalPath, so later releases retain both bindings.
param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$')][string]$SiteAlias)
$ErrorActionPreference='Stop'
Import-Module WebAdministration
$siteName='FashionStore'
$edgeHost=(Get-Content -LiteralPath 'C:\FashionStore\hostname.txt' -Raw).Trim()
$originalBindings=@(Get-WebBinding -Name $siteName -Protocol http | ForEach-Object { $_.bindingInformation })
if ($originalBindings -notcontains "*:80:$edgeHost") {throw 'Original IIS binding not found.'}
function Confirm-FashionStoreHost([string]$SiteHost) {
    $req=[Net.HttpWebRequest]::Create('http://127.0.0.1/Product')
    $req.Host=$SiteHost
    $req.Proxy=$null
    $req.AllowAutoRedirect=$false
    $req.Timeout=60000
    $response=$req.GetResponse()
    try {
        $reader=New-Object IO.StreamReader($response.GetResponseStream())
        try {
            if ([int]$response.StatusCode -ne 200 -or $reader.ReadToEnd() -notmatch 'Product/Details') {
                throw "Missing catalogue for $SiteHost"
            }
        } finally { $reader.Dispose() }
        Write-Output "$SiteHost /Product OK"
    } finally { $response.Close() }
}
Confirm-FashionStoreHost $edgeHost
$added=$false
try {
    if ($originalBindings -notcontains "*:80:$SiteAlias") {
        if (Get-WebBinding -Protocol http -Port 80 -HostHeader $SiteAlias) {throw 'A different IIS website already has this hostname.'}
        New-WebBinding -Name $siteName -Protocol http -IPAddress '*' -Port 80 -HostHeader $SiteAlias
        $added=$true
    }
    # IIS may briefly serve the default binding while the new host registration propagates.
    for ($attempt=1; $attempt -le 5; $attempt++) {
        try {
            Confirm-FashionStoreHost $SiteAlias
            break
        } catch {
            if (!$added -or $attempt -eq 5) { throw }
            Start-Sleep -Seconds 2
        }
    }
    Confirm-FashionStoreHost $edgeHost
} catch {
    if ($added) {Remove-WebBinding -Name $siteName -Protocol http -IPAddress '*' -Port 80 -HostHeader $SiteAlias}
    throw
}
