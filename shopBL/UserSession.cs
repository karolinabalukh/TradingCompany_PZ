using System;
using System.Collections.Generic;
using System.Text;
using shopDAL_EF; 

namespace shopBL
{
    public class UserSession : IUserSession
    {
        public TblUser? CurrentUser { get; private set; }
        public bool IsLoggedIn => CurrentUser != null;

        public void Login(TblUser user)
        {
            CurrentUser = user;
        }


        public void Logout()
        {
            CurrentUser = null;
        }
    }
}