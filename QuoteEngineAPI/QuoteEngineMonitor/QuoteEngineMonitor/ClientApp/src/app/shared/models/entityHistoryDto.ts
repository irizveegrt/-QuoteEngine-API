
export class EntityHistoryDto {
  constructor(
    public entityId: string,
    public entity: string,
    public userName: string,
    public changeType: string,
    public attribute: string,
    public previousValue: string,
    public currentValue: string,
    public description: string,
    public details: string,
    public timestamp: string)  { }
}
