using System.ComponentModel.DataAnnotations;
using shopDTO;

namespace shopMVC.Models
{
    public class RegisterViewModel
    {
        [Display(Name = "Логін")]
        [Required(ErrorMessage = "Введіть логін.")]
        [StringLength(50, ErrorMessage = "Логін має містити до 50 символів.")]
        public string Login { get; set; } = string.Empty;

        [Display(Name = "Ім’я")]
        [Required(ErrorMessage = "Введіть ім’я.")]
        [StringLength(100, ErrorMessage = "Ім’я має містити до 100 символів.")]
        public string FirstName { get; set; } = string.Empty;

        [Display(Name = "Прізвище")]
        [Required(ErrorMessage = "Введіть прізвище.")]
        [StringLength(100, ErrorMessage = "Прізвище має містити до 100 символів.")]
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Пароль")]
        [Required(ErrorMessage = "Введіть пароль.")]
        [MinLength(6, ErrorMessage = "Пароль має містити щонайменше 6 символів.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Підтвердження пароля")]
        [Required(ErrorMessage = "Повторіть пароль.")]
        [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Ключове слово для відновлення пароля")]
        [Required(ErrorMessage = "Введіть ключове слово.")]
        [StringLength(100, ErrorMessage = "Ключове слово має містити до 100 символів.")]
        [DataType(DataType.Password)]
        public string SecretWord { get; set; } = string.Empty;

        [Display(Name = "Стать")]
        [StringLength(20, ErrorMessage = "Стать має містити до 20 символів.")]
        public string? Gender { get; set; }

        [Display(Name = "Адреса")]
        [StringLength(255, ErrorMessage = "Адреса має містити до 255 символів.")]
        public string? Address { get; set; }

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Введіть email.")]
        [StringLength(150, ErrorMessage = "Email має містити до 150 символів.")]
        [EmailAddress(ErrorMessage = "Введіть коректний email.")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Телефон")]
        [RegularExpression(
            @"^\+?\d{10,13}$",
            ErrorMessage = "Введіть від 10 до 13 цифр. На початку дозволено +.")]
        [DataType(DataType.PhoneNumber)]
        public string? Phone { get; set; }

        [Display(Name = "Номер банківської картки")]
        [Required(ErrorMessage = "Введіть номер картки.")]
        [RegularExpression(
            @"^(?:[0-9]{16}|[0-9]{4}(?: [0-9]{4}){3})$",
            ErrorMessage = "Номер картки має містити 16 цифр.")]
        public string CardNumber { get; set; } = string.Empty;

        public UserDTO ToUserDto()
        {
            return new UserDTO
            {
                Login = Login,
                FirstName = FirstName,
                LastName = LastName,
                SecretWord = SecretWord,
                Gender = Gender,
                Address = Address,
                Email = Email,
                Phone = Phone
            };
        }

        public BankCardDTO ToCardDto()
        {
            return new BankCardDTO
            {
                Number = CardNumber.Replace(" ", string.Empty)
            };
        }
    }
}