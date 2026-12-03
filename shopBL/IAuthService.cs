using shopDAL_EF;
using shopDTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace shopBL
{
    public interface IAuthService
    {
        TblUser? Login(string login, string password);
        void RegisterGuest(UserDTO userDto, BankCardDTO cardDto, string password, string confirmPassword);
        bool RecoverPassword(string login, string secretWord, string newPassword);
        UserDTO? ValidateCredentials(string login, string password);
    }
}