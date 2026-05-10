CREATE PROCEDURE sp_ApproveOrder
    @OrderId INT,
    @ApprovedBy NVARCHAR(450),
    @RowVersion BINARY(8)
AS
BEGIN
    SET NOCOUNT ON;

    -- Start Transaction
    BEGIN TRANSACTION;

    BEGIN TRY
        -- Check if the order exists and is pending
        IF NOT EXISTS (SELECT 1 FROM Orders WHERE Id = @OrderId AND Status = 1)
        BEGIN
            ROLLBACK TRANSACTION;
            RAISERROR('Order not found or is not in Pending status.', 16, 1);
            RETURN;
        END

        -- Update the order if the RowVersion matches
        UPDATE Orders
        SET 
            Status = 2, -- Approved
            ApprovedById = @ApprovedBy,
            ApprovedDate = GETUTCDATE()
        WHERE Id = @OrderId AND RowVersion = @RowVersion;

        -- Check if any row was updated (Concurrency Check)
        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRANSACTION;
            RAISERROR('Concurrency conflict: The order has been modified by another user.', 16, 1);
            RETURN;
        END

        -- Get User Email for Audit Log
        DECLARE @UserEmail NVARCHAR(256);
        SELECT @UserEmail = Email FROM AspNetUsers WHERE Id = @ApprovedBy;

        -- Insert Audit Log
        INSERT INTO AuditLogs (Action, EntityName, EntityId, UserId, UserEmail, Timestamp, Details)
        VALUES ('Approve', 'Order', CAST(@OrderId AS NVARCHAR(50)), @ApprovedBy, ISNULL(@UserEmail, 'Unknown'), GETUTCDATE(), 'Order approved via stored procedure');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        RAISERROR(@ErrorMessage, 16, 1);
    END CATCH
END
GO
