/* ============================================================================
   Kyberware 1.1 — Financny dashboard: navrh SQL schemy (MS SQL, navrh na review)
   ----------------------------------------------------------------------------
   Tvar podla zadania: jeden riadok = jedna metrika za CELY ROK, mesiace su
   stlpce (Januar..December) + Q1..Q4 + Y. Q a Y su COMPUTED PERSISTED —
   fyzicky ulozene a indexovatelne, ale VZDY spocitane z mesiacov (nemozu sa
   rozist s datami). Po schvaleni sa navrh prenesie do EF Core entity
   + migracie (Kyberware.Infrastructure), toto je zdroj pravdy navrhu.
   ============================================================================ */

/* Spolocnosti skupiny — dashboard prepina Skupina / jednotlive firmy. */
CREATE TABLE dbo.Companies
(
    Id        INT IDENTITY(1, 1) NOT NULL,
    Name      NVARCHAR(200)      NOT NULL,  -- napr. MAGORS s.r.o.
    Ico       NVARCHAR(12)       NULL,      -- IČO (volitelne, pre parovanie s uctovnictvom)
    IsActive  BIT                NOT NULL CONSTRAINT DF_Companies_IsActive DEFAULT (1),

    CONSTRAINT PK_Companies PRIMARY KEY (Id),
    CONSTRAINT UQ_Companies_Name UNIQUE (Name)
);

/* ----------------------------------------------------------------------------
   Rocne financne riadky — jadro dashboardu.

   Jeden riadok = (firma, rok, scenar, typ, kategoria):
     - Scenario:  'Skutocnost' | 'Forecast'  — bullet graf porovnava tieto dva
                  riadky mesiac po mesiaci (obrys = Forecast, vypln = Skutocnost).
     - Type:      'Prijem' | 'Naklad' | 'Capex' | 'Opex'  (podla zadania).
     - Category:  volitelne clenenie v ramci typu (Mzdy, Prevadzka, Material,
                  IT, Marketing, Ostatne...). NULL = suhrnny riadok typu.
                  POZOR na konvenciu: pre jeden (firma, rok, scenar, typ) pouzivaj
                  BUD jeden suhrnny riadok (Category NULL), ALEBO rozpad na
                  kategorie — nie oboje, inak by sucty dvojili. Vynucuje aplikacia
                  (DB to pri NULL kategorii unique indexom nezastrazi).
   ---------------------------------------------------------------------------- */
CREATE TABLE dbo.FinanceLines
(
    Id         BIGINT IDENTITY(1, 1) NOT NULL,
    CompanyId  INT                   NOT NULL,
    [Year]     SMALLINT              NOT NULL,
    Scenario   NVARCHAR(16)          NOT NULL,
    [Type]     NVARCHAR(16)          NOT NULL,
    Category   NVARCHAR(64)          NULL,

    /* mesiace — hodnoty v EUR (kladne; ci ide o naklad/prijem urcuje Type) */
    Januar     DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Januar    DEFAULT (0),
    Februar    DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Februar   DEFAULT (0),
    Marec      DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Marec     DEFAULT (0),
    April      DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_April     DEFAULT (0),
    Maj        DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Maj       DEFAULT (0),
    Jun        DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Jun       DEFAULT (0),
    Jul        DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Jul       DEFAULT (0),
    August     DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_August    DEFAULT (0),
    September  DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_September DEFAULT (0),
    Oktober    DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_Oktober   DEFAULT (0),
    November   DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_November  DEFAULT (0),
    December   DECIMAL(18, 2) NOT NULL CONSTRAINT DF_FinanceLines_December  DEFAULT (0),

    /* kvartaly a rok — computed PERSISTED: fyzicky v riadku, vzdy konzistentne */
    Q1 AS (Januar + Februar + Marec)                PERSISTED,
    Q2 AS (April + Maj + Jun)                       PERSISTED,
    Q3 AS (Jul + August + September)                PERSISTED,
    Q4 AS (Oktober + November + December)           PERSISTED,
    Y  AS (Januar + Februar + Marec + April + Maj + Jun
         + Jul + August + September + Oktober + November + December) PERSISTED,

    /* audit — odkial hodnoty prisli (import z DB/CSV, konektor POHODA, rucne) */
    Source      NVARCHAR(32)  NOT NULL CONSTRAINT DF_FinanceLines_Source DEFAULT (N'Import'),
    CreatedUtc  DATETIME2(0)  NOT NULL CONSTRAINT DF_FinanceLines_CreatedUtc DEFAULT (SYSUTCDATETIME()),
    UpdatedUtc  DATETIME2(0)  NULL,

    CONSTRAINT PK_FinanceLines PRIMARY KEY (Id),
    CONSTRAINT FK_FinanceLines_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies (Id),
    CONSTRAINT CK_FinanceLines_Year     CHECK ([Year] BETWEEN 2000 AND 2100),
    CONSTRAINT CK_FinanceLines_Scenario CHECK (Scenario IN (N'Skutocnost', N'Forecast')),
    CONSTRAINT CK_FinanceLines_Type     CHECK ([Type] IN (N'Prijem', N'Naklad', N'Capex', N'Opex')),
    /* jeden riadok na kombinaciu (NULL kategoria sa v MS SQL v UNIQUE povazuje
       za hodnotu, takze suhrnny riadok je tiez chraneny pred duplicitou) */
    CONSTRAINT UQ_FinanceLines UNIQUE (CompanyId, [Year], Scenario, [Type], Category)
);

/* Dotazy dashboardu idu vzdy cez firmu+rok (pripadne cely rok skupiny) —
   pokryva ich unique index vyssie; tento pomaha konsolidacii cez vsetky firmy. */
CREATE NONCLUSTERED INDEX IX_FinanceLines_Year_Scenario
    ON dbo.FinanceLines ([Year], Scenario) INCLUDE (CompanyId, [Type], Category, Y);

/* ----------------------------------------------------------------------------
   Priklady citania (ako ich pouzije /api/v1/finance):

   -- bullet graf: forecast vs skutocnost po mesiacoch, skupina, rok 2026
   SELECT Scenario, SUM(Januar) AS Januar, SUM(Februar) AS Februar, /* ... */ SUM(Y) AS Y
   FROM dbo.FinanceLines
   WHERE [Year] = 2026 AND [Type] = N'Prijem'
   GROUP BY Scenario;

   -- struktura nakladov podla kategorii (skutocnost, tento rok)
   SELECT Category, SUM(Y) AS Spolu
   FROM dbo.FinanceLines
   WHERE [Year] = 2026 AND Scenario = N'Skutocnost'
     AND [Type] IN (N'Naklad', N'Opex', N'Capex') AND Category IS NOT NULL
   GROUP BY Category ORDER BY Spolu DESC;

   -- rocne vysledky 2021–2025 (prijmy vs naklady)
   SELECT [Year], [Type], SUM(Y) AS Spolu
   FROM dbo.FinanceLines
   WHERE Scenario = N'Skutocnost' AND [Year] BETWEEN 2021 AND 2025
   GROUP BY [Year], [Type];
   ---------------------------------------------------------------------------- */

/* ----------------------------------------------------------------------------
   Planovane zakazky — vstupuju do Forecast scenara (prepocitava aplikacia:
   vazena hodnota = Value * Probability/100, rozlozena od StartMonth na Span
   mesiacov do riadku Forecast/Prijem daneho roka).
   ---------------------------------------------------------------------------- */
CREATE TABLE dbo.PlannedOrders
(
    Id          BIGINT IDENTITY(1, 1) NOT NULL,
    CompanyId   INT            NOT NULL,
    Name        NVARCHAR(200)  NOT NULL,
    Value       DECIMAL(18, 2) NOT NULL,          -- EUR
    Probability TINYINT        NOT NULL,          -- 0–100 %
    [Year]      SMALLINT       NOT NULL,
    StartMonth  TINYINT        NOT NULL,          -- 1–12
    SpanMonths  TINYINT        NOT NULL CONSTRAINT DF_PlannedOrders_Span DEFAULT (1),
    CreatedUtc  DATETIME2(0)   NOT NULL CONSTRAINT DF_PlannedOrders_CreatedUtc DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_PlannedOrders PRIMARY KEY (Id),
    CONSTRAINT FK_PlannedOrders_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies (Id),
    CONSTRAINT CK_PlannedOrders_Probability CHECK (Probability BETWEEN 0 AND 100),
    CONSTRAINT CK_PlannedOrders_StartMonth  CHECK (StartMonth BETWEEN 1 AND 12),
    CONSTRAINT CK_PlannedOrders_Span        CHECK (SpanMonths BETWEEN 1 AND 24)
);

CREATE NONCLUSTERED INDEX IX_PlannedOrders_Company_Year
    ON dbo.PlannedOrders (CompanyId, [Year]);
