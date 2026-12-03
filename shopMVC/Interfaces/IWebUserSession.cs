using shopDTO;

namespace shopMVC.Interfaces
{
    public interface IWebUserSession
    {
        Task SignInAsync(UserDTO user, bool isPersistent);

        Task SignOutAsync();
    }
}