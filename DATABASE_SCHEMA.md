# 📊 مخطط قاعدة البيانات - InsureFlex

## الجداول الأساسية

### 1. Customers
```sql
CREATE TABLE Customers (
    CustomerID INT PRIMARY KEY IDENTITY(1,1),
    CustomerType CHAR(1) NOT NULL, -- 'I' = Individual, 'C' = Company
    FullName NVARCHAR(250),
    CompanyName NVARCHAR(250),
    IDNumber NVARCHAR(50) UNIQUE,
    DateOfBirth DATE,
    OccupationID INT,
    MaritalStatus NVARCHAR(50),
    IBAN NVARCHAR(100),
    CreatedDate DATETIME DEFAULT GETDATE(),
    ModifiedDate DATETIME,
    Status NVARCHAR(50) DEFAULT 'Active', -- Active, Inactive, Blocked
    FOREIGN KEY (OccupationID) REFERENCES Occupations(OccupationID)
);
```

### 2. CustomerContacts
```sql
CREATE TABLE CustomerContacts (
    ContactID INT PRIMARY KEY IDENTITY(1,1),
    CustomerID INT NOT NULL,
    Phone NVARCHAR(20),
    Email NVARCHAR(150),
    ContactType NVARCHAR(50), -- Mobile, Office, Home
    IsPrimary BIT,
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID) ON DELETE CASCADE
);
```

### 3. Beneficiaries
```sql
CREATE TABLE Beneficiaries (
    BeneficiaryID INT PRIMARY KEY IDENTITY(1,1),
    CustomerID INT NOT NULL,
    FullName NVARCHAR(250),
    Relation NVARCHAR(100),
    Percentage DECIMAL(5,2),
    IDNumber NVARCHAR(50),
    BankAccount NVARCHAR(50),
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID) ON DELETE CASCADE
);
```

### 4. Agents
```sql
CREATE TABLE Agents (
    AgentID INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(250) NOT NULL,
    CommissionPercent DECIMAL(5,2),
    Status NVARCHAR(50) DEFAULT 'Active',
    LicenseNumber NVARCHAR(100),
    LicenseExpiry DATE,
    CreatedDate DATETIME DEFAULT GETDATE()
);
```

### 5. Occupations
```sql
CREATE TABLE Occupations (
    OccupationID INT PRIMARY KEY IDENTITY(1,1),
    OccupationName NVARCHAR(200) NOT NULL,
    RiskDegree DECIMAL(3,2), -- 0.8 - 2.0 multiplier
    Category NVARCHAR(100)
);
```

### 6. InsuranceProducts
```sql
CREATE TABLE InsuranceProducts (
    ProductID INT PRIMARY KEY IDENTITY(1,1),
    ProductCode NVARCHAR(50) UNIQUE NOT NULL,
    ProductName NVARCHAR(250) NOT NULL,
    InsuranceBranch NVARCHAR(100), -- General, Health, Life, Specialty
    InsuranceType NVARCHAR(100), -- Motor, Fire, Marine, etc.
    SubType NVARCHAR(100),
    IsGroup BIT DEFAULT 0,
    BasePremiumRate DECIMAL(10,4),
    Description NVARCHAR(MAX),
    DynamicFormSchema NVARCHAR(MAX), -- JSON schema
    RequiredDocuments NVARCHAR(MAX), -- JSON array
    CreatedDate DATETIME DEFAULT GETDATE(),
    Status NVARCHAR(50) DEFAULT 'Active'
);
```

### 7. Policies
```sql
CREATE TABLE Policies (
    PolicyID INT PRIMARY KEY IDENTITY(1,1),
    PolicyNumber NVARCHAR(50) UNIQUE NOT NULL,
    CustomerID INT NOT NULL,
    ProductID INT NOT NULL,
    InsuranceBranch NVARCHAR(100),
    InsuranceType NVARCHAR(100),
    IsGroupPolicy BIT DEFAULT 0,
    MasterPolicyID INT, -- Self-referencing for group policies
    IssueDate DATETIME,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    SumInsured DECIMAL(15,2),
    PremiumAmount DECIMAL(15,2),
    PaidPremium DECIMAL(15,2) DEFAULT 0,
    DeductibleAmount DECIMAL(15,2),
    PaymentFrequency CHAR(1), -- 'A'=Annual, 'S'=Semi-annual, 'Q'=Quarterly, 'M'=Monthly
    AgentID INT,
    RenewalDate DATE,
    Status NVARCHAR(50) DEFAULT 'Active', -- Active, Expired, Cancelled, Suspended, PendingUW
    ExtendedData NVARCHAR(MAX), -- JSON additional data
    CreatedDate DATETIME DEFAULT GETDATE(),
    ModifiedDate DATETIME,
    CreatedBy INT,
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID),
    FOREIGN KEY (ProductID) REFERENCES InsuranceProducts(ProductID),
    FOREIGN KEY (AgentID) REFERENCES Agents(AgentID),
    FOREIGN KEY (MasterPolicyID) REFERENCES Policies(PolicyID),
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserID)
);
```

### 8. PolicyMembers (للوثائق الجماعية)
```sql
CREATE TABLE PolicyMembers (
    MemberID INT PRIMARY KEY IDENTITY(1,1),
    PolicyID INT NOT NULL,
    CustomerID INT, -- nullable for non-customer members
    FullName NVARCHAR(250),
    Relation NVARCHAR(100),
    StartDate DATE,
    EndDate DATE,
    SumInsured DECIMAL(15,2),
    Benefits NVARCHAR(MAX), -- JSON
    Status NVARCHAR(50) DEFAULT 'Active',
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE,
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID)
);
```

### 9. MotorPolicyDetails
```sql
CREATE TABLE MotorPolicyDetails (
    PolicyID INT PRIMARY KEY,
    VehicleType NVARCHAR(100),
    ChassisNumber NVARCHAR(50) UNIQUE,
    PlateNumber NVARCHAR(50),
    Brand NVARCHAR(100),
    Model NVARCHAR(100),
    Year INT,
    VehicleValue DECIMAL(15,2),
    UsageType NVARCHAR(100), -- Private, Commercial, Taxi
    AddOnCovers NVARCHAR(MAX), -- JSON array
    EngineCC INT,
    Transmission NVARCHAR(50),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 10. PropertyFireDetails
```sql
CREATE TABLE PropertyFireDetails (
    PolicyID INT PRIMARY KEY,
    PropertyType NVARCHAR(100),
    Location NVARCHAR(MAX),
    ConstructionType NVARCHAR(100),
    AreaSqm DECIMAL(10,2),
    BuildingValue DECIMAL(15,2),
    ContentsValue DECIMAL(15,2),
    StockValue DECIMAL(15,2),
    CoverType NVARCHAR(100), -- Building, Contents, Both
    PerilsCovered NVARCHAR(MAX), -- JSON
    YearBuilt INT,
    FireRating NVARCHAR(50),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 11. EngineeringDetails
```sql
CREATE TABLE EngineeringDetails (
    PolicyID INT PRIMARY KEY,
    EngineeringType NVARCHAR(50), -- CAR, EAR, MBP, EEL
    ProjectName NVARCHAR(250),
    ContractNo NVARCHAR(100),
    ContractValue DECIMAL(15,2),
    ContractorName NVARCHAR(250),
    PeriodOfCover NVARCHAR(MAX), -- JSON {startDate, endDate}
    SiteLocation NVARCHAR(MAX),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 12. MarineDetails
```sql
CREATE TABLE MarineDetails (
    PolicyID INT PRIMARY KEY,
    MarineType NVARCHAR(100), -- Cargo, Hull, Protection&Indemnity
    VesselName NVARCHAR(250),
    Voyage NVARCHAR(250),
    CargoDescription NVARCHAR(MAX),
    CargoValue DECIMAL(15,2),
    Packaging NVARCHAR(MAX),
    InstituteClauses NVARCHAR(50),
    CoverFrom DATE,
    CoverTo DATE,
    Flag NVARCHAR(50),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 13. LiabilityDetails
```sql
CREATE TABLE LiabilityDetails (
    PolicyID INT PRIMARY KEY,
    LiabilityType NVARCHAR(100), -- General, Professional, Directors&Officers
    LimitOfIndemnity DECIMAL(15,2),
    DeductiblePerClaim DECIMAL(15,2),
    GeographicalScope NVARCHAR(250),
    BusinessActivity NVARCHAR(MAX),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 14. PersonalAccidentDetails
```sql
CREATE TABLE PersonalAccidentDetails (
    PolicyID INT PRIMARY KEY,
    InsuredPersonName NVARCHAR(250),
    SumInsured_Death DECIMAL(15,2),
    SumInsured_PTD DECIMAL(15,2), -- Permanent Total Disablement
    SumInsured_TTD DECIMAL(15,2), -- Temporary Total Disablement
    SumInsured_Medical DECIMAL(15,2),
    DailyBenefit_TTD DECIMAL(15,2),
    DayOfBenefitStart INT, -- days after accident
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 15. MedicalPolicyMembers
```sql
CREATE TABLE MedicalPolicyMembers (
    MemberID INT PRIMARY KEY IDENTITY(1,1),
    PolicyID INT NOT NULL,
    ReferenceCustomerID INT, -- Customer record for individual in group
    FullName NVARCHAR(250),
    IDNumber NVARCHAR(50),
    Relation NVARCHAR(100), -- Self, Spouse, Child, Parent
    DateOfBirth DATE,
    Gender CHAR(1),
    PreExistingConditions NVARCHAR(MAX), -- JSON
    CoverageTier NVARCHAR(100), -- Bronze, Silver, Gold, Platinum
    AnnualLimit DECIMAL(15,2),
    SubLimits NVARCHAR(MAX), -- JSON {hospitalization, outpatient, etc.}
    Network NVARCHAR(100), -- In-network provider code
    ChronicCoverage BIT,
    DeductibleAmount DECIMAL(15,2),
    CoInsurancePercent DECIMAL(5,2),
    Status NVARCHAR(50) DEFAULT 'Active',
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE,
    FOREIGN KEY (ReferenceCustomerID) REFERENCES Customers(CustomerID)
);
```

### 16. LifePolicyDetails
```sql
CREATE TABLE LifePolicyDetails (
    PolicyID INT PRIMARY KEY,
    LifeType NVARCHAR(100), -- Term, Endowment, Whole Life
    InsuredPersonName NVARCHAR(250),
    InsuredAgeAtEntry INT,
    PolicyTermYears INT,
    SumAssured DECIMAL(15,2),
    PremiumPaymentTerm INT, -- in years
    PremiumPaymentMode NVARCHAR(50), -- Monthly, Quarterly, Annual
    Riders NVARCHAR(MAX), -- JSON array
    MaturityDate DATE,
    SurrenderValue DECIMAL(15,2),
    BonusRate DECIMAL(5,2),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 17. TravelPolicyDetails
```sql
CREATE TABLE TravelPolicyDetails (
    PolicyID INT PRIMARY KEY,
    TripStartDate DATE,
    TripEndDate DATE,
    DestinationCountries NVARCHAR(MAX), -- JSON array
    TravelersInfo NVARCHAR(MAX), -- JSON
    CoverType NVARCHAR(100), -- Single trip, Annual Multi-trip
    CoverageArea NVARCHAR(100), -- Worldwide, Europe, Asia
    Benefits NVARCHAR(MAX), -- JSON
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 18. BondDetails
```sql
CREATE TABLE BondDetails (
    PolicyID INT PRIMARY KEY,
    BondType NVARCHAR(100), -- Performance, Bid, Advance Payment, Tender
    BeneficiaryName NVARCHAR(250),
    BondAmount DECIMAL(15,2),
    BondPeriod NVARCHAR(MAX), -- JSON {startDate, endDate}
    IssuedOn DATE,
    EffectiveDate DATE,
    ExpiryDate DATE,
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE
);
```

### 19. PolicyAttributes (EAV - Entity-Attribute-Value)
```sql
CREATE TABLE PolicyAttributes (
    AttributeID INT PRIMARY KEY IDENTITY(1,1),
    PolicyID INT NOT NULL,
    AttributeKey NVARCHAR(100),
    AttributeValue NVARCHAR(MAX),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID) ON DELETE CASCADE,
    INDEX IX_PolicyAttribute (PolicyID, AttributeKey)
);
```

### 20. Claims
```sql
CREATE TABLE Claims (
    ClaimID INT PRIMARY KEY IDENTITY(1,1),
    ClaimNumber NVARCHAR(50) UNIQUE NOT NULL,
    PolicyID INT NOT NULL,
    ClaimDate DATETIME,
    LossDate DATE,
    LossCategory NVARCHAR(100),
    Description NVARCHAR(MAX),
    ClaimedAmount DECIMAL(15,2),
    FinalApprovedAmount DECIMAL(15,2),
    RecoveryAmount DECIMAL(15,2) DEFAULT 0,
    SalvageValue DECIMAL(15,2) DEFAULT 0,
    NetPayable DECIMAL(15,2),
    Status NVARCHAR(50) DEFAULT 'Pending', -- Pending, UnderReview, Approved, Rejected, Paid, OnHold
    AdjusterID INT,
    CreatedBy INT,
    ApprovedBy INT,
    ApprovalDate DATETIME,
    CreatedDate DATETIME DEFAULT GETDATE(),
    ModifiedDate DATETIME,
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID),
    FOREIGN KEY (AdjusterID) REFERENCES Users(UserID),
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserID),
    FOREIGN KEY (ApprovedBy) REFERENCES Users(UserID)
);
```

### 21. ClaimDocuments
```sql
CREATE TABLE ClaimDocuments (
    DocumentID INT PRIMARY KEY IDENTITY(1,1),
    ClaimID INT NOT NULL,
    DocumentType NVARCHAR(100), -- PoliceReport, RepairEstimate, Invoice, etc.
    DocumentName NVARCHAR(250),
    FilePath NVARCHAR(500),
    FileSize BIGINT,
    UploadDate DATETIME DEFAULT GETDATE(),
    UploadedBy INT,
    IsMandatory BIT,
    FOREIGN KEY (ClaimID) REFERENCES Claims(ClaimID) ON DELETE CASCADE,
    FOREIGN KEY (UploadedBy) REFERENCES Users(UserID)
);
```

### 22. ReinsuranceTreaties
```sql
CREATE TABLE ReinsuranceTreaties (
    TreatyID INT PRIMARY KEY IDENTITY(1,1),
    TreatyName NVARCHAR(250) NOT NULL,
    Type NVARCHAR(50), -- Facultative, Treaty, Quota-Share, Excess of Loss
    ReinsurerName NVARCHAR(250),
    SharePercent DECIMAL(5,2),
    LimitPerRisk DECIMAL(15,2),
    LimitPerEvent DECIMAL(15,2),
    InsuranceBranchCovered NVARCHAR(MAX), -- JSON array
    InsuranceTypeCovered NVARCHAR(MAX), -- JSON array
    CommissionPercent DECIMAL(5,2),
    TermStartDate DATE,
    TermEndDate DATE,
    Status NVARCHAR(50) DEFAULT 'Active',
    CreatedDate DATETIME DEFAULT GETDATE()
);
```

### 23. PolicyReinsuranceCession
```sql
CREATE TABLE PolicyReinsuranceCession (
    CessionID INT PRIMARY KEY IDENTITY(1,1),
    PolicyID INT NOT NULL,
    TreatyID INT NOT NULL,
    CededAmount DECIMAL(15,2),
    ReinsurerShare DECIMAL(5,2),
    CommissionAmount DECIMAL(15,2),
    Status NVARCHAR(50) DEFAULT 'Active',
    CreatedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (PolicyID) REFERENCES Policies(PolicyID),
    FOREIGN KEY (TreatyID) REFERENCES ReinsuranceTreaties(TreatyID)
);
```

### 24. Transactions
```sql
CREATE TABLE Transactions (
    TransactionID INT PRIMARY KEY IDENTITY(1,1),
    TransactionType NVARCHAR(50), -- Premium, Claim, Commission, ReinsurerPremium, Recovery
    Amount DECIMAL(15,2),
    TransactionDate DATETIME DEFAULT GETDATE(),
    ReferenceType NVARCHAR(50), -- Policy, Claim, Agent, Reinsurer
    ReferenceID INT,
    Description NVARCHAR(MAX),
    Status NVARCHAR(50) DEFAULT 'Pending', -- Pending, Posted, Reversed
    CreatedBy INT,
    ReverseTransactionID INT,
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserID)
);
```

### 25. Users
```sql
CREATE TABLE Users (
    UserID INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(100) UNIQUE NOT NULL,
    Email NVARCHAR(150) UNIQUE,
    PasswordHash NVARCHAR(500),
    FullName NVARCHAR(250),
    Role NVARCHAR(50), -- Admin, Underwriter, Agent, ClaimsManager, Accountant, Customer
    AgentID INT,
    IsActive BIT DEFAULT 1,
    LastLoginDate DATETIME,
    CreatedDate DATETIME DEFAULT GETDATE(),
    ModifiedDate DATETIME,
    FOREIGN KEY (AgentID) REFERENCES Agents(AgentID)
);
```

### 26. AuditLog
```sql
CREATE TABLE AuditLog (
    LogID INT PRIMARY KEY IDENTITY(1,1),
    UserID INT,
    Action NVARCHAR(100), -- Create, Update, Delete
    TableName NVARCHAR(100),
    RecordID NVARCHAR(100),
    OldValues NVARCHAR(MAX), -- JSON
    NewValues NVARCHAR(MAX), -- JSON
    Timestamp DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
```

## الفهارس الرئيسية

```sql
CREATE INDEX IX_Policies_Customer ON Policies(CustomerID);
CREATE INDEX IX_Policies_Product ON Policies(ProductID);
CREATE INDEX IX_Policies_Status ON Policies(Status);
CREATE INDEX IX_Claims_Policy ON Claims(PolicyID);
CREATE INDEX IX_Claims_Status ON Claims(Status);
CREATE INDEX IX_Transactions_RefType ON Transactions(ReferenceType, ReferenceID);
CREATE INDEX IX_AuditLog_User ON AuditLog(UserID, Timestamp);
```
