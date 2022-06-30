using System.Xml.Serialization;

namespace ServiceAvailabilityAPI.Handlers.Lumen
{
    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
   // [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute("tMLHeader", Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public class tMLHeader
    {

        private string transportIDField;

        private string correlationIDField;
    
        private string trackIDField;

        private string applicationTypeField;
        private string applicationVersionField;
        private string FromField;

        private string ToField;

        private System.DateTime sendTimestampField;

        private string retryCountField;

        /// <remarks/>
        [XmlAttribute(Namespace = "")]
        public string TransportID
        {
            get
            {
                return this.transportIDField;
            }
            set
            {
                this.transportIDField = value;
            }
        }

        /// <remarks/>
        [XmlAttribute(Namespace = "")]
        public string CorrelationID
        {
            get
            {
                return this.correlationIDField;
            }
            set
            {
                this.correlationIDField = value;
            }
        }

        /// <remarks/>
        public string TrackID
        {
            get
            {
                return this.trackIDField;
            }
            set
            {
                this.trackIDField = value;
            }
        }

        /// <remarks/>
        public string ApplicationType
        {
            get
            {
                return this.applicationTypeField;
            }
            set
            {
                this.applicationTypeField = value;
            }
        }

        /// <remarks/>
        public string ApplicationVersion
        {
            get
            {
                return this.applicationVersionField;
            }
            set
            {
                this.applicationVersionField = value;
            }
        }


        /// <remarks/>
        public string From
        {
            get
            {
                return this.FromField;
            }
            set
            {
                this.FromField = value;
            }
        }

        /// <remarks/>
        public string To
        {
            get
            {
                return this.ToField;
            }
            set
            {
                this.ToField = value;
            }
        }

        /// <remarks/>
        public System.DateTime SendTimestamp
        {
            get
            {
                return this.sendTimestampField;
            }
            set
            {
                this.sendTimestampField = value;
            }
        }

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute(DataType = "integer")]
        public string RetryCount
        {
            get
            {
                return this.retryCountField;
            }
            set
            {
                this.retryCountField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class OK
    {
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class RequestAcknowledgement
    {

        private bool acknowledgementField;

        private string reasonField;

        /// <remarks/>
        public bool Acknowledgement
        {
            get
            {
                return this.acknowledgementField;
            }
            set
            {
                this.acknowledgementField = value;
            }
        }

        /// <remarks/>
        public string Reason
        {
            get
            {
                return this.reasonField;
            }
            set
            {
                this.reasonField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class Result
    {

        private string resultIDField;

        /// <remarks/>
        public string ResultID
        {
            get
            {
                return this.resultIDField;
            }
            set
            {
                this.resultIDField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class ResultWaitingNotification
    {

        private Result[] resultField;

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute("Result")]
        public Result[] Result
        {
            get
            {
                return this.resultField;
            }
            set
            {
                this.resultField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class GetResult
    {

        private string resultIDField;

        /// <remarks/>
        public string ResultID
        {
            get
            {
                return this.resultIDField;
            }
            set
            {
                this.resultIDField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true, Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class ResultAcknowledgement
    {

        private string resultIDField;

        /// <remarks/>
        public string ResultID
        {
            get
            {
                return this.resultIDField;
            }
            set
            {
                this.resultIDField = value;
            }
        }
    }

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute("ExceptionDescription", Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class ExceptionDescription_Type
    {

        private ExceptionType_Type typeField;

        private ExceptionDetails[] exceptionDetailsField;

        /// <remarks/>
        public ExceptionType_Type Type
        {
            get
            {
                return this.typeField;
            }
            set
            {
                this.typeField = value;
            }
        }

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute("ExceptionDetails")]
        public ExceptionDetails[] ExceptionDetails
        {
            get
            {
                return this.exceptionDetailsField;
            }
            set
            {
                this.exceptionDetailsField = value;
            }
        }
    }

    ///// <remarks/>
    //[System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    //[System.SerializableAttribute()]
    //[System.Xml.Serialization.XmlTypeAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    //public enum ExceptionType_Type
    //{

    //    /// <remarks/>
    //    GENERAL_FAILURE,

    //    /// <remarks/>
    //    GENERAL_ERROR_RETRYABLE,

    //    /// <remarks/>
    //    TRANSPORT_FAILURE,

    //    /// <remarks/>
    //    TRANSPORT_ERROR_RETRYABLE,

    //    /// <remarks/>
    //    SECURITY_PROBLEM,

    //    /// <remarks/>
    //    RESOURCE_PROBLEM_RETRYABLE,

    //    /// <remarks/>
    //    FUNCTION_NOT_SUPPORTED,

    //    /// <remarks/>
    //    INVALID_MESSAGE_FORMAT,

    //    /// <remarks/>
    //    RETURN_RESULT_PROBLEM,

    //    /// <remarks/>
    //    DUPLICATE_INVOCATION,

    //    /// <remarks/>
    //    INVALID_ATTRIBUTE,

    //    /// <remarks/>
    //    MISSING_ATTRIBUTE,

    //    /// <remarks/>
    //    INVALID_DATA_VALUE,
    //}

    /// <remarks/>
    [System.CodeDom.Compiler.GeneratedCodeAttribute("xsd", "4.6.1055.0")]
    [System.SerializableAttribute()]
    [System.Diagnostics.DebuggerStepThroughAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd")]
    [System.Xml.Serialization.XmlRootAttribute(Namespace = "http://tml.t1m1.org/tML.Transport.xsd", IsNullable = false)]
    public partial class ExceptionDetails
    {

        private string codeField;

        private string descriptionField;

        private string additionalInfoField;

        /// <remarks/>
        public string Code
        {
            get
            {
                return this.codeField;
            }
            set
            {
                this.codeField = value;
            }
        }

        /// <remarks/>
        public string Description
        {
            get
            {
                return this.descriptionField;
            }
            set
            {
                this.descriptionField = value;
            }
        }

        /// <remarks/>
        public string AdditionalInfo
        {
            get
            {
                return this.additionalInfoField;
            }
            set
            {
                this.additionalInfoField = value;
            }
        }
    }

}
