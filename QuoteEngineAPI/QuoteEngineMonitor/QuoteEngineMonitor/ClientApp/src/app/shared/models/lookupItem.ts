export class LookupItem {
   public type: string = "";
    disabled?: boolean;
    displayValue?: string;
    employeeId?: string;
    key?: boolean;
    name: string | undefined;
    relatedNameValue?: LookupItem[];
    value: string | undefined;
    valueId?: string;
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

