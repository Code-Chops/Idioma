namespace CodeChops.Idioma;

/// <summary>
/// A set that holds a text for every member of an enum, in one language. For example,
/// <c>OrderStatusLocalizationNl</c> holds the Dutch wording of <c>OrderStatus.Pending</c> and
/// <c>OrderStatus.Shipped</c>.
/// </summary>
/// <remarks>
/// <para>
/// Write it as any other set, and list this interface in place of <see cref="ILocalizationSet"/> in every language
/// (<c>LOC206</c>). The contract then gets every member of the enum, so a missing text is build error <c>CS0535</c>.
/// </para>
/// <para>
/// The generated class gets a text per member, keyed by the member's name, and the method <c>GetTextByValue</c>:
/// <c>OrderStatusLocalization.GetTextByValue(order.Status)</c>. The rules:
/// </para>
/// <list type="bullet">
/// <item>A member's text is a property. A method with a member's name is build error <c>LOC400</c>.</item>
/// <item>No text can be named <c>GetTextByValue</c> (<c>LOC300</c>).</item>
/// <item>Members that share a value each need a text, and <c>GetTextByValue</c> gives the first one's. Naming another,
/// as in <c>OrderStatus.None.GetText()</c>, is build warning <c>LOC600</c>.</item>
/// <item>A value that isn't a member shows as <see cref="Enum.ToString()"/> writes it. A combination of flags is the
/// exception. In an enum marked <see cref="FlagsAttribute"/>, each flag gives its own text.</item>
/// <item>A text that isn't a member is build warning <c>LOC305</c>, because <c>GetTextByValue</c> never gives it.</item>
/// </list>
/// </remarks>
/// <example>
/// <code>
/// public enum OrderStatus { Pending, Shipped }
///
/// public class OrderStatusLocalizationEn : IEnumLocalizationSet&lt;OrderStatus&gt;, IOrderStatusLocalization
/// {
///     public string Pending => "Pending";
///     public string Shipped => "Shipped";
/// }
///
/// public class OrderStatusLocalizationNl : IEnumLocalizationSet&lt;OrderStatus&gt;, IOrderStatusLocalization
/// {
///     public string Pending => "In behandeling";
///     public string Shipped => "Verzonden";
/// }
///
/// // For a user whose UI culture is nl-NL: "Verzonden".
/// string status = OrderStatusLocalization.GetTextByValue(OrderStatus.Shipped);
/// </code>
/// </example>
/// <typeparam name="TEnum">The enum whose members the set has a text for.</typeparam>
public interface IEnumLocalizationSet<TEnum> : ILocalizationSet
    where TEnum : struct, Enum;
