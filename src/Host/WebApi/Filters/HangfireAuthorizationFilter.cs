using BuildingBlocks.Application.Security;
using Hangfire.Dashboard;

namespace WebApi.Filters
{
    /// <summary>
    /// Panel yalnız Development'ta açılır (bkz. Program.cs). İş kuyruğu bütün firmalara ortaktır; bir firmanın
    /// yöneticisi üretimde diğer firmaların işlerini görmemelidir.
    /// </summary>
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) => context.GetHttpContext().User.IsInRole(Roles.Admin);
    }
}
