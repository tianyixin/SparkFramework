using System;

namespace Spark.Runtime.UI
{
    internal sealed partial class UIModule
    {
        public event Action<UIViewOpenedArgs> OnViewOpened;

        public event Action<UIViewClosedArgs> OnViewClosed;

        public event Action<UIFocusChangedArgs> OnFocusChanged;
    }
}
