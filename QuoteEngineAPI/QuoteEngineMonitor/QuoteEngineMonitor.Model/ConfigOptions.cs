namespace QuoteEngineMonitor.Model
{
	public class ConfigOptions
	{
		public string ApplicationName { get; set; }
		public string ApplicationCode { get; set; }
		public string QuotingConnectionString { get; set; }
		public string CornerstoneConnectionString { get; set; }

		public RedisConfig RedisConnection { get; set; }
	}

	public class RedisConfig
	{
		public string Url { get; set; }

		public string User { get; set; }

		public string Password { get; set; }

		public bool Enabled { get; set; }
	}
}
