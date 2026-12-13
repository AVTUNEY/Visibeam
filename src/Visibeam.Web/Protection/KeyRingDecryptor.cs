using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;

namespace Visibeam.Web.Protection;

public sealed class KeyRingDecryptor(IServiceProvider services) : IXmlDecryptor
{
    public XElement Decrypt(XElement encryptedElement)
    {
        var cipher = new KeyRingCipher(services.GetRequiredService<ProtectionOptions>());
        return XElement.Parse(Encoding.UTF8.GetString(cipher.Decrypt(Convert.FromBase64String(encryptedElement.Value))));
    }
}
