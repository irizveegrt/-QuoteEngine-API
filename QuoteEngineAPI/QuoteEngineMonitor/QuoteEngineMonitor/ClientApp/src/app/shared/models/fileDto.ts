export class FileDto  {
    constructor(
        public id: number = 0,
        public name: string = "",
        public type: string = "",
        public size: number = 0,
        public date: string = "",
        public userName: string = "",
    ){}
}
