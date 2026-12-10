using Rock.Plugin;

namespace cc.newspring.AttendedCheckIn.Migrations
{
    /// <summary>
    /// Secures the Rock Attended Check-in site. The site was originally created without any
    /// security rules, which left every attended check-in page open to anonymous visitors.
    /// Rules are only added when the site and its pages have no rules yet, so security that an
    /// administrator has already configured is kept.
    /// </summary>
    [MigrationNumber( 4, "17.0" )]
    public class SecureCheckinSite : Migration
    {
        /// <summary>
        /// The commands to run to migrate plugin to the specific version
        /// </summary>
        public override void Up()
        {
            Sql( @"
                DECLARE @SiteId INT = (SELECT [Id] FROM [Site] WHERE [Guid] = '30FB46F7-4814-4691-852A-04FB56CC07F0')
                DECLARE @SiteEntityTypeId INT = (SELECT [Id] FROM [EntityType] WHERE [Name] = 'Rock.Model.Site')
                DECLARE @PageEntityTypeId INT = (SELECT [Id] FROM [EntityType] WHERE [Name] = 'Rock.Model.Page')
                DECLARE @LoginPageId INT = (SELECT [Id] FROM [Page] WHERE [Guid] = '03CB988A-138C-448B-A43D-8891844EEB18')

                IF @SiteId IS NOT NULL AND @SiteEntityTypeId IS NOT NULL
                BEGIN
                    -- Only add rules when nothing has been secured on the site or any of its pages yet
                    IF NOT EXISTS (
                        SELECT 1 FROM [Auth]
                        WHERE [EntityTypeId] = @SiteEntityTypeId AND [EntityId] = @SiteId
                    )
                    AND NOT EXISTS (
                        SELECT 1 FROM [Auth] a
                        INNER JOIN [Page] p ON p.[Id] = a.[EntityId]
                        INNER JOIN [Layout] l ON l.[Id] = p.[LayoutId]
                        WHERE a.[EntityTypeId] = @PageEntityTypeId AND l.[SiteId] = @SiteId
                    )
                    BEGIN
                        -- Allow View to All Authenticated Users
                        INSERT INTO [Auth] ([EntityTypeId], [EntityId], [Order], [Action], [AllowOrDeny], [SpecialRole], [GroupId], [Guid])
                        VALUES (@SiteEntityTypeId, @SiteId, 0, 'View', 'A', 2, NULL, '6C1B2F0E-4D0B-4E55-9A4F-2E7B9C3B6A01')

                        -- Deny View to All Users
                        INSERT INTO [Auth] ([EntityTypeId], [EntityId], [Order], [Action], [AllowOrDeny], [SpecialRole], [GroupId], [Guid])
                        VALUES (@SiteEntityTypeId, @SiteId, 1, 'View', 'D', 1, NULL, '6C1B2F0E-4D0B-4E55-9A4F-2E7B9C3B6A02')
                    END

                    -- Give the site a login page so anonymous visitors are asked to sign in
                    IF @LoginPageId IS NOT NULL
                    BEGIN
                        UPDATE [Site] SET [LoginPageId] = @LoginPageId
                        WHERE [Id] = @SiteId AND [LoginPageId] IS NULL
                    END
                END
            " );
        }

        /// <summary>
        /// The commands to undo a migration from a specific version
        /// </summary>
        public override void Down()
        {
            // Down migrations are not supported in the plugin system. Security rules are left in place.
        }
    }
}
