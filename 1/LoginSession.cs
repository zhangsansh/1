using System;

namespace _1
{
    public static class LoginSession
    {
        public static bool IsLoggedIn { get; private set; }
        public static bool IsSuperAdmin { get; private set; }
        public static int? UserId { get; private set; }
        public static string UserName { get; private set; }
        public static string Permission { get; private set; }

        public static void SignInEmployee(SysUser user, string permission, string displayName = null)
        {
            if (user == null)
            {
                throw new ArgumentNullException("user");
            }

            IsLoggedIn = true;
            IsSuperAdmin = false;
            UserId = user.Id;
            UserName = string.IsNullOrWhiteSpace(displayName) ? user.Username : displayName;
            Permission = string.IsNullOrWhiteSpace(permission) ? "普通用户" : permission;
        }

        public static void SignInSuperAdmin()
        {
            IsLoggedIn = true;
            IsSuperAdmin = true;
            UserId = null;
            UserName = "admin";
            Permission = "超级管理员";
        }

        public static void SignOut()
        {
            IsLoggedIn = false;
            IsSuperAdmin = false;
            UserId = null;
            UserName = null;
            Permission = null;
        }
    }
}
