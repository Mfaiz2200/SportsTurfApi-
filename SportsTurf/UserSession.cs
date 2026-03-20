using SportsTurf.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf
{
    public static class UserSession
    {
       
        private static User _LoggedUser;  //store current user in user session class.

        
        public static User LoggedUser       //gwt logged user.
        {
            get { return _LoggedUser; }
        }

        public static void SetUserSession(User user)  //sets the logged user into session
        {
            _LoggedUser = user;
        }

        public static void ClearSession()  // for logging out
        {
            _LoggedUser = null;
        }

        public static bool IsLoggedIn()  //checks is user is logged in
        {
            return _LoggedUser != null;
        }
        public static void SimulateLogin()  //for testing REMOVE AT END.
        {
            using (var context = new SportsTurfDbContext())
            {

                _LoggedUser = context.Users.FirstOrDefault(); // gets first user in table
            }
        }
    }
}
