BEGIN TRANSACTION;

-- 1. Ensure Legacy Archive User (User ID 2 was visitor@stylethread.com with 9 orders)
UPDATE AspNetUsers
SET Email = 'legacy_archive@stylethread.com',
    NormalizedEmail = 'LEGACY_ARCHIVE@STYLETHREAD.COM',
    UserName = 'legacy_archive@stylethread.com',
    NormalizedUserName = 'LEGACY_ARCHIVE@STYLETHREAD.COM',
    FirstName = 'Legacy',
    LastName = 'Archive',
    Address = 'Archive Storage',
    EmailConfirmed = 1
WHERE Id = 2;

-- 2. Re-anchor historical orders from User 3 (1 order) and User 4 (3 orders) to User 2 (Legacy Archive)
UPDATE [Order]
SET CustomerId = 2
WHERE CustomerId IN (3, 4);

-- Re-anchor any return requests, reviews, addresses
UPDATE ReturnRequests SET CustomerId = 2 WHERE CustomerId IN (3, 4);
UPDATE Review SET CustomerId = 2 WHERE CustomerId IN (3, 4);
UPDATE CustomerAddresses SET CustomerId = 2 WHERE CustomerId IN (3, 4);

-- Clear test items in Cart & Wishlist for old test users
DELETE FROM Cart WHERE CustomerId IN (1, 2, 3, 4, 5, 6, 7);
DELETE FROM Wishlist WHERE CustomerId IN (1, 2, 3, 4, 5, 6, 7);

-- Clear obsolete test memberships
DELETE FROM TenantUserMemberships;

-- 3. Provision / Update Fresh Users with verified hash for Password@123:
-- Hash: AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==

-- A) Platform Super Admin: superadmin@platform.com (User ID 4)
UPDATE AspNetUsers
SET Email = 'superadmin@platform.com',
    NormalizedEmail = 'SUPERADMIN@PLATFORM.COM',
    UserName = 'superadmin@platform.com',
    NormalizedUserName = 'SUPERADMIN@PLATFORM.COM',
    FirstName = 'Platform',
    LastName = 'SuperAdmin',
    Address = 'Platform Global HQ',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 4;

DELETE FROM AspNetUserRoles WHERE UserId = 4;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (4, 1); -- SuperAdministrator

-- B) StyleThread Store Admin: admin@stylethread.com (User ID 1)
UPDATE AspNetUsers
SET Email = 'admin@stylethread.com',
    NormalizedEmail = 'ADMIN@STYLETHREAD.COM',
    UserName = 'admin@stylethread.com',
    NormalizedUserName = 'ADMIN@STYLETHREAD.COM',
    FirstName = 'StyleThread',
    LastName = 'Admin',
    Address = 'StyleThread HQ',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 1;

DELETE FROM AspNetUserRoles WHERE UserId = 1;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (1, 2); -- Administrator

UPDATE Tenants SET OwnerCustomerId = 1 WHERE TenantId = 1;
INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (1, 1, 'StoreAdmin', 1, GETUTCDATE());

-- C) Urban Threads Store Admin: admin@urbanthreads.com (User ID 3)
UPDATE AspNetUsers
SET Email = 'admin@urbanthreads.com',
    NormalizedEmail = 'ADMIN@URBANTHREADS.COM',
    UserName = 'admin@urbanthreads.com',
    NormalizedUserName = 'ADMIN@URBANTHREADS.COM',
    FirstName = 'Urban',
    LastName = 'Admin',
    Address = 'Urban Threads Flagship',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 3;

DELETE FROM AspNetUserRoles WHERE UserId = 3;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (3, 2); -- Administrator

UPDATE Tenants SET OwnerCustomerId = 3 WHERE TenantId = 2;
INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (2, 3, 'StoreAdmin', 1, GETUTCDATE());

-- D) Luxum Burg Store Admin: admin@luxumburg.com (User ID 5)
UPDATE AspNetUsers
SET Email = 'admin@luxumburg.com',
    NormalizedEmail = 'ADMIN@LUXUMBURG.COM',
    UserName = 'admin@luxumburg.com',
    NormalizedUserName = 'ADMIN@LUXUMBURG.COM',
    FirstName = 'Luxum',
    LastName = 'Admin',
    Address = 'Luxum Burg Studio',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 5;

DELETE FROM AspNetUserRoles WHERE UserId = 5;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (5, 2); -- Administrator

UPDATE Tenants SET OwnerCustomerId = 5 WHERE TenantId = 4;
INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (4, 5, 'StoreAdmin', 1, GETUTCDATE());

-- E) StyleThread Customer: customer@stylethread.com (User ID 6)
UPDATE AspNetUsers
SET Email = 'customer@stylethread.com',
    NormalizedEmail = 'CUSTOMER@STYLETHREAD.COM',
    UserName = 'customer@stylethread.com',
    NormalizedUserName = 'CUSTOMER@STYLETHREAD.COM',
    FirstName = 'StyleThread',
    LastName = 'Customer',
    Address = '101 Style Blvd',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 6;

DELETE FROM AspNetUserRoles WHERE UserId = 6;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (6, 4); -- Visitor

INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (1, 6, 'StoreCustomer', 1, GETUTCDATE());

-- F) Urban Threads Customer: customer@urbanthreads.com (User ID 7)
UPDATE AspNetUsers
SET Email = 'customer@urbanthreads.com',
    NormalizedEmail = 'CUSTOMER@URBANTHREADS.COM',
    UserName = 'customer@urbanthreads.com',
    NormalizedUserName = 'CUSTOMER@URBANTHREADS.COM',
    FirstName = 'Urban',
    LastName = 'Customer',
    Address = '202 Urban Ave',
    PasswordHash = 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
    SecurityStamp = NEWID(),
    ConcurrencyStamp = NEWID(),
    EmailConfirmed = 1
WHERE Id = 7;

DELETE FROM AspNetUserRoles WHERE UserId = 7;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (7, 4); -- Visitor

INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (2, 7, 'StoreCustomer', 1, GETUTCDATE());

-- G) Luxum Burg Customer: customer@luxumburg.com
IF NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'customer@luxumburg.com')
BEGIN
    INSERT INTO AspNetUsers (
        FirstName, LastName, Address, UserName, NormalizedUserName,
        Email, NormalizedEmail, EmailConfirmed, PasswordHash,
        SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled,
        LockoutEnabled, AccessFailedCount
    ) VALUES (
        'Luxum', 'Customer', '303 Interior Lane', 'customer@luxumburg.com', 'CUSTOMER@LUXUMBURG.COM',
        'customer@luxumburg.com', 'CUSTOMER@LUXUMBURG.COM', 1, 'AQAAAAIAAYagAAAAEDz1E3cp9m+FYb1bX86E8p8lh7nIs0TEgJPAcZTRcGvspU7RnN8UVkiJqU2f5K0Jcw==',
        NEWID(), NEWID(), 0, 0, 0, 0
    );
END

DECLARE @luxumCustId INT;
SELECT @luxumCustId = Id FROM AspNetUsers WHERE Email = 'customer@luxumburg.com';

DELETE FROM AspNetUserRoles WHERE UserId = @luxumCustId;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (@luxumCustId, 4); -- Visitor

INSERT INTO TenantUserMemberships (TenantId, UserId, Role, Status, AssignedAt)
VALUES (4, @luxumCustId, 'StoreCustomer', 1, GETUTCDATE());

-- Legacy archive user role Visitor
DELETE FROM AspNetUserRoles WHERE UserId = 2;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (2, 4);

-- Audit log
INSERT INTO TenantAuditLogs (TenantId, ActorUserId, Action, Details, CreatedAt)
VALUES (1, 4, 'FRESH_USER_SETUP', 'Automated safe fresh user seeding completed with 13 historical orders preserved.', GETUTCDATE());

COMMIT TRANSACTION;
