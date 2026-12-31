using System.Windows.Forms;

namespace LockKeys
{
    public partial class LockKeyScroll : PopupForm
    {
        public LockKeyScroll()
        {
            InitializeComponent();
            InitializePopup();
        }

        protected override Label StatusLabel
        {
            get { return label1; }
        }

        protected override Label IconLabel
        {
            get { return label3; }
        }

        protected override Timer DismissTimer
        {
            get { return timer1; }
        }

        protected override Timer FadeTimer
        {
            get { return fadeTimer; }
        }
    }
}
