namespace AgeOfEnlightenment.Spellcasting
{
    /// <summary>
    /// One implementation per <see cref="RouteStepActionType"/>.
    /// Register a new handler in <see cref="SpellRouteActionExecutor"/>.
    /// </summary>
    public interface IRouteStepActionHandler
    {
        RouteStepActionType Type { get; }
        void Execute(RouteStepAction action, SpellActionContext context);
    }
}
