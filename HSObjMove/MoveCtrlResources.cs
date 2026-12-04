using System.IO;
using System.Reflection;

namespace HSObjMove;

// HS1 fix build: the window's AssetBundle is now a plain embedded file (Resources/objmoveresources.unity3d)
// instead of a .resx entry, so the project builds the same way in any Visual Studio version.
internal static class MoveCtrlResources
{
	internal const string BundleName = "HSObjMove.objmoveresources.unity3d";

	internal static byte[] objmoveresources
	{
		get
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(BundleName))
			{
				if (stream == null)
				{
					throw new FileNotFoundException("MoveController: embedded resource missing: " + BundleName);
				}
				byte[] array = new byte[stream.Length];
				int num = 0;
				while (num < array.Length)
				{
					int num2 = stream.Read(array, num, array.Length - num);
					if (num2 <= 0)
					{
						break;
					}
					num += num2;
				}
				return array;
			}
		}
	}
}
