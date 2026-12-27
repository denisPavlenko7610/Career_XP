using System;
using System.Runtime.InteropServices;
using CareerXP;

namespace CareerXP.Infrastructure.Persistence
{
	public sealed class WebBrowserSaveStorage : IWebSaveStorage
	{
		public SaveStatus Read(out string payload)
		{
#if UNITY_WEBGL && !UNITY_EDITOR
			int status = CareerXpReadSave(out IntPtr payloadPointer);

			if (status != 0)
			{
				payload = null;

				return status == 1 ? SaveStatus.NotFound : SaveStatus.Unavailable;
			}

			if (payloadPointer == IntPtr.Zero)
			{
				payload = null;

				return SaveStatus.Failed;
			}

			try
			{
				payload = Marshal.PtrToStringUTF8(payloadPointer);

				return payload == null ? SaveStatus.Failed : SaveStatus.Succeeded;
			}
			finally
			{
				CareerXpFreeSaveString(payloadPointer);
			}
#else
			payload = null;

			return SaveStatus.Unavailable;
#endif
		}

		public SaveStatus Write(string payload)
		{
			if (payload == null)
			{

				return SaveStatus.InvalidData;
			}

#if UNITY_WEBGL && !UNITY_EDITOR

			return MapStatus(CareerXpWriteSave(payload));
#else

			return SaveStatus.Unavailable;
#endif
		}

		public SaveStatus Delete()
		{
#if UNITY_WEBGL && !UNITY_EDITOR

			return MapStatus(CareerXpDeleteSave());
#else

			return SaveStatus.Unavailable;
#endif
		}

#if UNITY_WEBGL && !UNITY_EDITOR
		[DllImport("__Internal")]
		private static extern int CareerXpReadSave(out IntPtr payloadPointer);

		[DllImport("__Internal")]
		private static extern int CareerXpWriteSave(string payload);

		[DllImport("__Internal")]
		private static extern int CareerXpDeleteSave();

		[DllImport("__Internal")]
		private static extern void CareerXpFreeSaveString(IntPtr payloadPointer);
#endif

		private static SaveStatus MapStatus(int status)
		{
			switch (status)
			{
				case 0:

					return SaveStatus.Succeeded;
				case 1:

					return SaveStatus.QuotaExceeded;
				case 2:

					return SaveStatus.Unavailable;
				default:

					return SaveStatus.Failed;
			}
		}
	}
}