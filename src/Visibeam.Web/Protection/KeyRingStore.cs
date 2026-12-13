using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Visibeam.Storage.Protection;

namespace Visibeam.Web.Protection;

internal sealed class KeyRingStore(ProtectionKeys keys) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() => [.. keys.Read().Select(static content => XElement.Parse(content))];

    public void StoreElement(XElement element, string friendlyName) => keys.Add(friendlyName, element.ToString(SaveOptions.DisableFormatting));
}
