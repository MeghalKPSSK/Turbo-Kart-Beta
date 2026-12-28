// Asked before a race on a phone held upright. Nothing starts until it is answered.
export default function TurnPhone({ onStay }) {
    return (
        <div className="turn-phone" role="dialog" aria-label="Turn your phone sideways">
            <i />
            <b>TURN YOUR PHONE SIDEWAYS</b>
            <span>You see twice as much of the road. The race waits for you.</span>
            <button onClick={onStay}>RACE UPRIGHT</button>
        </div>
    );
}
