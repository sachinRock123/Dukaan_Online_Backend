$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
SELECT 
    fk.name AS FK_Name,
    tp.name AS ParentTable,
    cp.name AS ParentColumn,
    tr.name AS ReferencedTable,
    cr.name AS ReferencedColumn
FROM sys.foreign_keys fk
INNER JOIN sys.tables tp ON fk.parent_object_id = tp.object_id
INNER JOIN sys.tables tr ON fk.referenced_object_id = tr.object_id
INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns cp ON fkc.parent_object_id = cp.object_id AND fkc.parent_column_id = cp.column_id
INNER JOIN sys.columns cr ON fkc.referenced_object_id = cr.object_id AND fkc.referenced_column_id = cr.column_id
WHERE tr.name = 'AspNetUsers'
ORDER BY tp.name;
"@
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['FK_Name']) | Table: $($reader['ParentTable']) ($($reader['ParentColumn'])) -> $($reader['ReferencedTable']) ($($reader['ReferencedColumn']))"
}
$reader.Close()
$conn.Close()
