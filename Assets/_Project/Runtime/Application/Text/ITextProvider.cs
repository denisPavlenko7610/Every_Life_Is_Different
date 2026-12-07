namespace LifeSim.Application.Text
{
	public interface ITextProvider
	{
		string Get(string key);

		string Format(string key, params object[] arguments);
	}
}
