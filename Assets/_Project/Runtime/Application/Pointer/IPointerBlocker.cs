namespace LifeSim.Application.Pointer
{
	public interface IPointerBlocker
	{
		bool IsPointerOverUi(float screenX, float screenY);
	}
}
