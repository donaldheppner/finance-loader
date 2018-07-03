/** Matches values bounded by a range, or an exact amount */
export class ValueRule {
    min: number;
    max: number;
    value: number;

    public Equals(value: ValueRule): boolean {
        return value.min === this.min &&
            value.max === this.max &&
            value.value === this.value;
    }
}
