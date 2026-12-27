namespace CreditFlow.Common.Constants
{
    public static class AppRoles
    {
        public const string SuperAdmin = "SuperAdmin";
        public const string TenantAdmin = "TenantAdmin";
        public const string Admin = TenantAdmin;
        public const string Supervisor = "Supervisor";
        public const string Analyst = "Analyst";
        public const string Collector = "Collector";
        public const string Auditor = "Auditor";
    }

    public static class SecurityPolicies
    {
        public const string SuperAdminOnly = "SuperAdminOnly";
        public const string TenantAdminOnly = "TenantAdminOnly";
        public const string CanManageUsers = "CanManageUsers";
        public const string CanManageTeams = "CanManageTeams";
        public const string CanViewTeamPerformance = "CanViewTeamPerformance";
        public const string CanManagePortfolios = "CanManagePortfolios";
        public const string CanViewAllPortfolios = "CanViewAllPortfolios";
        public const string CanWorkAssignedPortfolio = "CanWorkAssignedPortfolio";
        public const string AdminOnly = TenantAdminOnly;
        public const string CanManageCredits = "CanManageCredits";
        public const string CanRegisterPayments = "CanRegisterPayments";
        public const string CanManageCollections = "CanManageCollections";
        public const string CanViewReports = "CanViewReports";
        public const string CanApproveOperations = "CanApproveOperations";
        public const string CanManageCardSales = "CanManageCardSales";
        public const string CanExportReports = "CanExportReports";
        public const string CanManageWfm = "CanManageWfm";
        public const string CanViewAuditLogs = "CanViewAuditLogs";
    }
}
