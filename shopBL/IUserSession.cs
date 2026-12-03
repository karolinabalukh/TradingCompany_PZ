using shopDAL_EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace shopBL
{
    public interface IUserSession
    {
        TblUser? CurrentUser { get; }
        bool IsLoggedIn { get; }
        void Login(TblUser user);
        void Logout();
    }
}
