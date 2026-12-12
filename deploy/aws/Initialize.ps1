# Windows PowerShell 5.1. Run once through SSM on a new FashionStore server.
param([Parameter(Mandatory)][string]$SiteHost)
$ErrorActionPreference='Stop'
Set-Location C:\FashionStore
Import-Module WebAdministration
if(!(Test-Path IIS:\AppPools\FashionStore)){
    New-WebAppPool -Name FashionStore | Out-Null
    Set-ItemProperty IIS:\AppPools\FashionStore -Name managedRuntimeVersion -Value 'v4.0'
    Set-ItemProperty IIS:\AppPools\FashionStore -Name processModel.identityType -Value ApplicationPoolIdentity
}
$service=Get-Service | Where-Object {$_.Name -eq 'MSSQLSERVER' -or $_.Name -like 'MSSQL$*'} | Select-Object -First 1
if(!$service){throw 'SQL Server not installed'}
$sqlServer=if($service.Name -eq 'MSSQLSERVER'){'.'}else{'.\'+$service.Name.Substring(6)}
if($service.Status -ne 'Running'){Start-Service $service.Name}
$conn=New-Object System.Data.SqlClient.SqlConnection "Server=$sqlServer;Initial Catalog=master;Integrated Security=SSPI;Connection Timeout=20"
$conn.Open()
function Invoke-StoreSql([string]$Sql) {
  $cmd=$conn.CreateCommand()
  $cmd.CommandText=$Sql
  $cmd.CommandTimeout=120
  try{[void]$cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}
}
try{
    Invoke-StoreSql "EXEC sp_configure 'show advanced options',1;RECONFIGURE;EXEC sp_configure 'max server memory (MB)',512;RECONFIGURE;"
    $setup=[IO.File]::ReadAllText('C:\FashionStore\schema.sql')
    if($setup -match 'INSERT\s+INTO\s+\[dbo\]\.\[User\]'){throw 'Remove example logins first'}
    if(!(Test-Path 'C:\FashionStore\initialized')){
        foreach($batch in ($setup -split '(?im)^\s*GO\s*$')){
            if(![string]::IsNullOrWhiteSpace($batch)){Invoke-StoreSql $batch}
        }
        Invoke-StoreSql 'USE [eFashionStore]'
        foreach($table in 'InventoryTransaction','Return','Refund'){
            Invoke-StoreSql "IF COL_LENGTH('dbo.$table','User_Id') IS NULL ALTER TABLE dbo.[$table] ADD User_Id int NULL;"
            Invoke-StoreSql ("IF OBJECT_ID('dbo.FK_FS_#_User','F') IS NULL ALTER TABLE dbo.[#] ADD CONSTRAINT [FK_FS_#_User] FOREIGN KEY (User_Id) REFERENCES dbo.[User](Id);".Replace('#',$table))
            Invoke-StoreSql "IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.$table') AND name='IX_User_Id') CREATE INDEX IX_User_Id ON dbo.[$table](User_Id);"
        }
        Invoke-StoreSql "IF NOT EXISTS(SELECT 1 FROM dbo.Product WHERE IsActive=1) THROW 50000,'Missing products',1;"
        Invoke-StoreSql "INSERT INTO dbo.RolePermission (RoleId, PermissionId, CreatedDate) SELECT r.Id,p.Id,GETDATE() FROM dbo.Role r CROSS JOIN dbo.Permission p WHERE r.RoleName=N'Admin' AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId=r.Id AND x.PermissionId=p.Id);"
        New-Item -ItemType File C:\FashionStore\initialized | Out-Null
    }
    Invoke-StoreSql "USE master; IF SUSER_ID(N'IIS APPPOOL\FashionStore') IS NULL CREATE LOGIN [IIS APPPOOL\FashionStore] FROM WINDOWS;"
    Invoke-StoreSql "USE eFashionStore; IF USER_ID(N'IIS APPPOOL\FashionStore') IS NULL CREATE USER [IIS APPPOOL\FashionStore] FOR LOGIN [IIS APPPOOL\FashionStore]; ALTER ROLE db_datareader ADD MEMBER [IIS APPPOOL\FashionStore]; ALTER ROLE db_datawriter ADD MEMBER [IIS APPPOOL\FashionStore];"
    $cmd=$conn.CreateCommand()
    $cmd.CommandText='SELECT COUNT(*) FROM eFashionStore.dbo.Product WHERE IsActive=1'
    "Active products: $($cmd.ExecuteScalar())"
}finally{$conn.Close()}
New-Item -Force -ItemType Directory -Path C:\FashionStore\releases,C:\FashionStore\uploads | Out-Null
Set-Content -Path C:\FashionStore\sql-instance.txt -Value $sqlServer -Encoding ASCII
Set-Content -Path C:\FashionStore\hostname.txt -Value $SiteHost -Encoding ASCII
& icacls C:\FashionStore\releases /grant 'IIS AppPool\FashionStore:(OI)(CI)RX' | Out-Null
if($LASTEXITCODE){throw 'Release permissions failed'}
& icacls C:\FashionStore\uploads /grant 'IIS AppPool\FashionStore:(OI)(CI)M' | Out-Null
if($LASTEXITCODE){throw 'Uploads permissions failed'}
Write-Output 'SQL and IIS ready'