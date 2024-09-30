/****** Object:  Table [dbo].[Flyway_Test]    Script Date: 4/25/2024 3:34:53 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Flyway_Test1](
	[PDFStyleId] [INT] IDENTITY(1,1) NOT NULL,
	[PDFStyle] [VARCHAR](30) NOT NULL,
	[PrintMethod] [VARCHAR](30) NOT NULL,
	[BillingType] [VARCHAR](30) NOT NULL,
	[CreateDate] [DATETIME] NOT NULL,
	[InactiveDate] [DATETIME] NULL
) ON [PRIMARY]
GO


