export class LookupItem {
    constructor(public type: string = "", public valueId: string = "", public value: string = "", public displayValue: string = "")
    {
        // NOP.
    }
}

class Descendants {
  constructor(public type: string = "", public valueIds: string[])
    {
        // NOP.
    }
}

export class LookupItemWithdDscendants extends LookupItem {
    constructor(public descendants: Descendants[])
    {
        super();
    }
}

