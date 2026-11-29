using System;

namespace _1
{
    public static class LoginSession
    {
        public static bool IsLoggedIn { get; private set; }
        public static string EmpNo { get; private set; }
        public static string UserName { get; private set; }
        public static string Permission { get; private set; }
        public static bool IsSuperAdmin { get; private set; }

        /// <summary>超级管理员登录：empNo / userName / permission</summary>
        public static void SignInSuperAdmin(string empNo, string userName, string permission)
        {
            EmpNo = empNo;
            UserName = userName;
            Permission = permission;
            IsSuperAdmin = true;
            IsLoggedIn = true;
        }

        /// <summary>普通员工登录：empNo / userName / permission（岗位名）</summary>
        public static void SignInEmployee(string empNo, string userName, string permission)
        {
            EmpNo = empNo;
            UserName = userName;
            Permission = permission;
            IsSuperAdmin = false;
            IsLoggedIn = true;
        }

        /// <summary>注销，清空全部登录态</summary>
        public static void SignOut()
        {
            EmpNo = null;
            UserName = null;
            Permission = null;
            IsSuperAdmin = false;
            IsLoggedIn = false;
        }
    }
}
