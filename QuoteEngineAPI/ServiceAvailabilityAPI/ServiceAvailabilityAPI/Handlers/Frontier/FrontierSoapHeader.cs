using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Handlers.Frontier
{
    public partial class FrontierSoapHeader
    {

        [System.Xml.Serialization.XmlRootAttribute("Security", Namespace = "http://schemas.xmlsoap.org/ws/2002/07/secext", IsNullable = false)]
        public class SecurityHeader
        {

            private UsernameTokenHeader usernameTokenField;

            [System.Xml.Serialization.XmlElement("UsernameToken")]
            public UsernameTokenHeader UsernameToken
            {
                get
                {
                    return this.usernameTokenField;
                }
                set
                {
                    this.usernameTokenField = value;
                }
            }

            public SecurityHeader()
            {
                this.usernameTokenField = new UsernameTokenHeader();
            }

        }

        [System.Xml.Serialization.XmlRootAttribute("UsernameTokenHeader")]
        public class UsernameTokenHeader
        {

            private string usernameField;
            private string passwordField;

            public string Username
            {
                get
                {
                    return this.usernameField;
                }
                set
                {
                    this.usernameField = value;
                }
            }

            public string Password
            {
                get
                {
                    return this.passwordField;
                }
                set
                {
                    this.passwordField = value;
                }
            }

        }
    }
}
