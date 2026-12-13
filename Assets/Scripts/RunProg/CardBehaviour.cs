using UnityEngine;

public interface ICardEffect
{
    void Start();               // subscribe to events
    void SetStacks(int stacks); // called at every pick, including the first
    void Stop();                // unsubscribe
}

public abstract class CardBehaviour : ScriptableObject
{
    public abstract ICardEffect Create();
}