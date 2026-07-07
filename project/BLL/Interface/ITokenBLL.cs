using project.Models;

namespace project.BLL.Interface
{
    public interface ITokenBLL
    {
        public string CreateToken(User user);

    }
}
