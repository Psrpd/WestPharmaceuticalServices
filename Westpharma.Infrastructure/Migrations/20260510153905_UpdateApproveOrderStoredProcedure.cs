using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Westpharma.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateApproveOrderStoredProcedure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER PROCEDURE sp_ApproveOrder
                    @OrderId INT,
                    @ApprovedBy NVARCHAR(450),
                    @RowVersion BINARY(8)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    BEGIN TRANSACTION;
                    BEGIN TRY
                        IF NOT EXISTS (SELECT 1 FROM Orders WHERE Id = @OrderId AND Status = 1)
                        BEGIN
                            ROLLBACK TRANSACTION;
                            RAISERROR('Order not found or is not in Pending status.', 16, 1);
                            RETURN;
                        END

                        UPDATE Orders
                        SET Status = 2, ApprovedById = @ApprovedBy, ApprovedDate = GETUTCDATE()
                        WHERE Id = @OrderId AND RowVersion = @RowVersion;

                        IF @@ROWCOUNT = 0
                        BEGIN
                            ROLLBACK TRANSACTION;
                            RAISERROR('Concurrency conflict: The order has been modified by another user.', 16, 1);
                            RETURN;
                        END

                        DECLARE @UserEmail NVARCHAR(256);
                        SELECT @UserEmail = Email FROM AspNetUsers WHERE Id = @ApprovedBy;

                        INSERT INTO AuditLogs (Action, EntityName, EntityId, UserId, UserEmail, Timestamp, Details)
                        VALUES ('Approve', 'Order', CAST(@OrderId AS NVARCHAR(50)), @ApprovedBy, ISNULL(@UserEmail, 'Unknown'), GETUTCDATE(), 'Order approved via stored procedure');

                        COMMIT TRANSACTION;
                    END TRY
                    BEGIN CATCH
                        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
                        RAISERROR(@ErrorMessage, 16, 1);
                    END CATCH
                END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER PROCEDURE sp_ApproveOrder
                    @OrderId INT,
                    @ApprovedBy NVARCHAR(450),
                    @RowVersion ROWVERSION
                AS
                BEGIN
                    SET NOCOUNT ON;
                    BEGIN TRANSACTION;
                    BEGIN TRY
                        IF NOT EXISTS (SELECT 1 FROM Orders WHERE Id = @OrderId AND Status = 1)
                        BEGIN
                            ROLLBACK TRANSACTION;
                            RAISERROR('Order not found or is not in Pending status.', 16, 1);
                            RETURN;
                        END

                        UPDATE Orders
                        SET Status = 2, ApprovedById = @ApprovedBy, ApprovedDate = GETUTCDATE()
                        WHERE Id = @OrderId AND RowVersion = @RowVersion;

                        IF @@ROWCOUNT = 0
                        BEGIN
                            ROLLBACK TRANSACTION;
                            RAISERROR('Concurrency conflict: The order has been modified by another user.', 16, 1);
                            RETURN;
                        END

                        INSERT INTO AuditLogs (Action, EntityName, EntityId, UserId, Timestamp, Details)
                        VALUES ('Approve', 'Order', CAST(@OrderId AS NVARCHAR(50)), @ApprovedBy, GETUTCDATE(), 'Order approved via stored procedure');

                        COMMIT TRANSACTION;
                    END TRY
                    BEGIN CATCH
                        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
                        RAISERROR(@ErrorMessage, 16, 1);
                    END CATCH
                END");
        }
    }
}
