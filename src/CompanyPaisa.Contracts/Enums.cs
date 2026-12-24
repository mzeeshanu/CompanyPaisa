namespace CompanyPaisa.Contracts;

/// <summary>Overall direction of a company, used to tint its bubble.</summary>
public enum TrendStatus
{
    Up,
    Flat,
    Down
}

/// <summary>What a region search covers: a whole country, or one US state / Canadian province.</summary>
public enum RegionKind
{
    Country,
    State
}

/// <summary>How results are ranked.</summary>
public enum CompanySort
{
    Revenue,
    Growth,
    Profit,
    Distance
}

/// <summary>How executives are ranked.</summary>
public enum ExecutiveSort
{
    /// <summary>Most recent year's total pay.</summary>
    Pay,
    /// <summary>Total pay over the history window (default 10 years), across all companies.</summary>
    TotalPay,
    /// <summary>Change in total pay versus the prior year.</summary>
    PayGrowth,
    Distance,
    Name
}

/// <summary>What an executive does, read from their title; a title can hold several ("President, COO and CFO").</summary>
public enum ExecutiveRole
{
    /// <summary>Chief executive officer.</summary>
    Ceo,
    /// <summary>Chief financial officer.</summary>
    Cfo,
    /// <summary>Chief operating officer.</summary>
    Coo,
    /// <summary>Chief technology, information, digital or data officer.</summary>
    Technology,
    /// <summary>General counsel or chief legal officer.</summary>
    Legal,
    /// <summary>Anyone whose title names none of the roles above.</summary>
    Other
}

/// <summary>Where a newly appointed officer came from, as the company's announcement puts it.</summary>
public enum HireOrigin
{
    /// <summary>The announcement doesn't clearly say.</summary>
    Unknown,
    /// <summary>Hired from outside the company.</summary>
    Outside,
    /// <summary>Already worked at the company.</summary>
    Promoted
}

/// <summary>A piece of a newly appointed executive's announced package.</summary>
public enum PackageItemKind
{
    Salary,
    /// <summary>Sign-on, make-whole or other one-time cash.</summary>
    SignOnCash,
    /// <summary>A bonus stated in dollars (guaranteed or target).</summary>
    Bonus,
    /// <summary>Restricted stock, RSUs and other equity with a stated value.</summary>
    Stock,
    PerformanceStock,
    Options,
    /// <summary>Relocation and other allowances.</summary>
    OtherCash
}

/// <summary>Granularity of a financial period.</summary>
public enum PeriodType
{
    Quarterly,
    Annual
}

/// <summary>What kind of site a company location is.</summary>
public enum LocationType
{
    Headquarters,
    Campus,
    Office,
    Plant
}
