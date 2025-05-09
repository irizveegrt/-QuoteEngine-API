using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Domain.Model
{
    public class SoapMessageInspector : IClientMessageInspector
    {
        public string LastRequestXml { get; private set; }
        public string LastResponseXml { get; private set; }

        public object BeforeSendRequest(ref Message request, System.ServiceModel.IClientChannel channel)
        {
            LastRequestXml = request.ToString();
            return request;
        }

        public void AfterReceiveReply(ref Message reply, object correlationState)
        {
            LastResponseXml = reply.ToString();
        }
    }

    public class SoapInspectorBehavior : IEndpointBehavior
    {
        private readonly SoapMessageInspector inspector_ = new SoapMessageInspector();

        public string rawSoapRequestXml => inspector_.LastRequestXml;
        public string rawSoapResponseXml => inspector_.LastResponseXml;
        public string soapRequestForCache =>
           inspector_?.LastRequestXml?.Replace("s:mustUnderstand=\"1\"", "");

        public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher endpointDispatcher)
        {
        }

        public void Validate(ServiceEndpoint endpoint)
        {
        }

        public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime clientRuntime)
        {
            clientRuntime.ClientMessageInspectors.Add(inspector_);
        }

        public static string ExtractResponseTagValue(string responseXml)
        {
            try
            {
                XDocument doc = XDocument.Parse(responseXml);
                var responseTag = FindDeepElement(doc.Root, "response").Value;
                return responseTag ?? string.Empty;
            }
            catch (Exception ex)
            {
                return string.Empty;
            }
        }

        private static XElement FindDeepElement(XElement element, string tagName)
        {
            if (element.Name.LocalName == tagName)
            {
                return element;
            }

            foreach (var childElement in element.Elements())
            {
                var foundElement = FindDeepElement(childElement, tagName);
                if (foundElement != null)
                {
                    return foundElement;
                }
            }

            return null;
        }
    }
}
