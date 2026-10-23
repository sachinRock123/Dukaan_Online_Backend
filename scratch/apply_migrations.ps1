$connectionString = "Server=localhost;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$conn.Open()

$migrationSql = @"
BEGIN TRANSACTION;

-- 1. Alter RequesterUserId in StoreRequests to allow NULL
IF EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'RequesterUserId' AND IS_NULLABLE = 'NO'
)
BEGIN
    DECLARE @fkName NVARCHAR(200);
    SELECT @fkName = fk.name
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
    INNER JOIN sys.tables t ON fkc.parent_object_id = t.object_id
    INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
    WHERE t.name = 'StoreRequests' AND c.name = 'RequesterUserId';

    IF @fkName IS NOT NULL
    BEGIN
        EXEC('ALTER TABLE StoreRequests DROP CONSTRAINT ' + @fkName);
    END;

    ALTER TABLE StoreRequests ALTER COLUMN RequesterUserId INT NULL;

    ALTER TABLE StoreRequests ADD CONSTRAINT FK_StoreRequests_AspNetUsers_RequesterUserId 
        FOREIGN KEY (RequesterUserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION;
END;

-- 2. Add columns to StoreRequests
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'ReferenceNumber')
BEGIN
    ALTER TABLE StoreRequests ADD ReferenceNumber NVARCHAR(50) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'BusinessName')
BEGIN
    ALTER TABLE StoreRequests ADD BusinessName NVARCHAR(255) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'BusinessCategory')
BEGIN
    ALTER TABLE StoreRequests ADD BusinessCategory NVARCHAR(100) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'TaxIdOrRegistrationNumber')
BEGIN
    ALTER TABLE StoreRequests ADD TaxIdOrRegistrationNumber NVARCHAR(100) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'BusinessAddress')
BEGIN
    ALTER TABLE StoreRequests ADD BusinessAddress NVARCHAR(500) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'WebsiteOrSocialUrl')
BEGIN
    ALTER TABLE StoreRequests ADD WebsiteOrSocialUrl NVARCHAR(255) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'EstimatedInventoryScale')
BEGIN
    ALTER TABLE StoreRequests ADD EstimatedInventoryScale NVARCHAR(100) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'CustomDomain')
BEGIN
    ALTER TABLE StoreRequests ADD CustomDomain NVARCHAR(255) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'OwnerFirstName')
BEGIN
    ALTER TABLE StoreRequests ADD OwnerFirstName NVARCHAR(100) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'OwnerLastName')
BEGIN
    ALTER TABLE StoreRequests ADD OwnerLastName NVARCHAR(100) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'InquiryNotes')
BEGIN
    ALTER TABLE StoreRequests ADD InquiryNotes NVARCHAR(MAX) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'RejectionReason')
BEGIN
    ALTER TABLE StoreRequests ADD RejectionReason NVARCHAR(MAX) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'AssignedAdminUserId')
BEGIN
    ALTER TABLE StoreRequests ADD AssignedAdminUserId INT NULL;
    ALTER TABLE StoreRequests ADD CONSTRAINT FK_StoreRequests_AspNetUsers_AssignedAdminUserId 
        FOREIGN KEY (AssignedAdminUserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests' AND COLUMN_NAME = 'ResubmittedAt')
BEGIN
    ALTER TABLE StoreRequests ADD ResubmittedAt DATETIME2 NULL;
END;

-- Backfill any existing StoreRequests via dynamic SQL
EXEC('UPDATE StoreRequests SET ReferenceNumber = ''APP-HISTORIC-'' + RIGHT(''0000'' + CAST(StoreRequestId AS VARCHAR(10)), 4) WHERE ReferenceNumber IS NULL;');
EXEC('UPDATE StoreRequests SET BusinessName = StoreName WHERE BusinessName IS NULL;');
EXEC('UPDATE StoreRequests SET BusinessCategory = ''Fashion & Apparel'' WHERE BusinessCategory IS NULL;');
EXEC('UPDATE StoreRequests SET OwnerFirstName = ''Store'' WHERE OwnerFirstName IS NULL;');
EXEC('UPDATE StoreRequests SET OwnerLastName = ''Owner'' WHERE OwnerLastName IS NULL;');

-- Create Unique Index on ReferenceNumber
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StoreRequests_ReferenceNumber')
BEGIN
    EXEC('CREATE UNIQUE NONCLUSTERED INDEX IX_StoreRequests_ReferenceNumber ON StoreRequests(ReferenceNumber) WHERE ReferenceNumber IS NOT NULL;');
END;

-- DesiredSlug Index
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StoreRequests_DesiredSlug')
BEGIN
    EXEC('CREATE NONCLUSTERED INDEX IX_StoreRequests_DesiredSlug ON StoreRequests(DesiredSlug);');
END;

-- 3. Add columns to Tenants
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Tenants' AND COLUMN_NAME = 'ActivatedAt')
BEGIN
    ALTER TABLE Tenants ADD ActivatedAt DATETIME2 NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Tenants' AND COLUMN_NAME = 'SuspendedAt')
BEGIN
    ALTER TABLE Tenants ADD SuspendedAt DATETIME2 NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Tenants' AND COLUMN_NAME = 'SuspensionReason')
BEGIN
    ALTER TABLE Tenants ADD SuspensionReason NVARCHAR(500) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Tenants' AND COLUMN_NAME = 'SourceApplicationId')
BEGIN
    ALTER TABLE Tenants ADD SourceApplicationId INT NULL;
    ALTER TABLE Tenants ADD CONSTRAINT FK_Tenants_StoreRequests_SourceApplicationId 
        FOREIGN KEY (SourceApplicationId) REFERENCES StoreRequests(StoreRequestId) ON DELETE NO ACTION;
END;

-- Backfill ActivatedAt for existing Active tenants
EXEC('UPDATE Tenants SET ActivatedAt = CreatedAt WHERE Status = 1 AND ActivatedAt IS NULL;');

COMMIT TRANSACTION;
"@

$cmd = $conn.CreateCommand()
$cmd.CommandText = $migrationSql
$cmd.CommandTimeout = 60
$rowsAffected = $cmd.ExecuteNonQuery()
Write-Host "Migration executed successfully! Result: $rowsAffected"

$conn.Close()
