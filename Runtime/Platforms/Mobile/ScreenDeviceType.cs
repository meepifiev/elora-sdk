using UnityEngine;

namespace Elora.SDK.Mobile
{
    public class ScreenDeviceType
    {
        private readonly float _tabletDiagonalInches;

        public ScreenDeviceType(float tabletDiagonalInches)
        {
            _tabletDiagonalInches = tabletDiagonalInches;
        }

        public DeviceType Of(int width, int height, float dotsPerInch)
        {
            if (dotsPerInch <= 0f)
            {
                return DeviceType.Mobile;
            }

            float diagonalInches = Mathf.Sqrt(width * (float)width + height * (float)height) / dotsPerInch;
            return diagonalInches >= _tabletDiagonalInches ? DeviceType.Tablet : DeviceType.Mobile;
        }
    }
}
