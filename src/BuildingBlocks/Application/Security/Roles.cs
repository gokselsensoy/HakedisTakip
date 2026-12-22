namespace BuildingBlocks.Application.Security
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string ProjectManager = "ProjectManager";
        public const string TechnicalOffice = "TechnicalOffice";
        public const string Site = "Site";
        public const string Finance = "Finance";

        public static readonly string[] All = [Admin, ProjectManager, TechnicalOffice, Site, Finance];
    }

    /// <summary>Yetki adları (ASP.NET policy adı olarak da kullanılır) ve hangi rollerde bulundukları.</summary>
    public static class Permissions
    {
        /// <summary>Proje, taşeron, sözleşme ve poz kataloğunu düzenleme.</summary>
        public const string ManageContracts = "ManageContracts";
        /// <summary>Hakediş açma, gecikme günü girme, onaya gönderme.</summary>
        public const string EditPayments = "EditPayments";
        public const string EnterQuantities = "EnterQuantities";
        public const string EditDeductions = "EditDeductions";
        public const string ApprovePayments = "ApprovePayments";

        public static readonly IReadOnlyDictionary<string, string[]> RolesByPermission = new Dictionary<string, string[]>
        {
            [ManageContracts] = [Roles.Admin, Roles.ProjectManager, Roles.TechnicalOffice],
            [EditPayments] = [Roles.Admin, Roles.ProjectManager, Roles.TechnicalOffice],
            [EnterQuantities] = [Roles.Admin, Roles.ProjectManager, Roles.TechnicalOffice, Roles.Site],
            [EditDeductions] = [Roles.Admin, Roles.ProjectManager, Roles.TechnicalOffice, Roles.Finance],
            [ApprovePayments] = [Roles.Admin, Roles.ProjectManager],
        };

        public static string[] ForRole(string role) =>
            RolesByPermission.Where(p => p.Value.Contains(role)).Select(p => p.Key).ToArray();
    }
}
