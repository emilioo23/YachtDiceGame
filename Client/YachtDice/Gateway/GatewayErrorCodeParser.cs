using System;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Xml;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Translates the faults of the server into the error codes of the client.
    /// </summary>
    public static class GatewayErrorCodeParser
    {
        private static readonly DataContractSerializer _serializer = new DataContractSerializer(typeof(ServerFault));

        /// <summary>
        /// Gets the gateway error code with the same name as the code sent by the server.
        /// </summary>
        /// <param name="fault">Fault received from the server.</param>
        /// <returns>The matching error code, or the unexpected error if there is none.</returns>
        public static GatewayErrorCode Parse(FaultException fault)
        {
            MessageFault message = fault.CreateMessageFault();
            string serverCode = string.Empty;
            GatewayErrorCode errorCode;

            if (message.HasDetail)
            {
                serverCode = ReadServerCode(message);
            }

            if (!Enum.TryParse(serverCode, out errorCode))
            {
                errorCode = GatewayErrorCode.UnexpectedError;
            }

            return errorCode;
        }

        private static string ReadServerCode(MessageFault message)
        {
            string serverCode = string.Empty;

            using (XmlDictionaryReader detail = message.GetReaderAtDetailContents())
            {
                if (_serializer.IsStartObject(detail))
                {
                    var serverFault = (ServerFault)_serializer.ReadObject(detail);
                    serverCode = serverFault.Code;
                }
            }

            return serverCode;
        }
    }
}
