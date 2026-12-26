namespace Dayline;

public partial class Planner
{
    static GraphicsView Icon(string name, int size = 24) => new()
    {
        InputTransparent = true, Drawable = new Symbol(name), HeightRequest = size, WidthRequest = size,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
    };

    static Grid IconButton(string icon, int size, int target, string description, Action action, Color? fill = null)
    {
        var button = new Button
        {
            BackgroundColor = fill ?? Colors.Transparent,
            CornerRadius = target / 2, Padding = 0,
            MinimumHeightRequest = target, MinimumWidthRequest = target
        };
        SemanticProperties.SetDescription(button, description);
        button.Clicked += (_, _) => action();
        return new Grid
        {
            WidthRequest = target, HeightRequest = target,
            Children = { button, Icon(icon, size) }
        };
    }

    sealed class Symbol(string name) : IDrawable
    {
        public void Draw(ICanvas c, RectF bounds)
        {
            c.Scale(bounds.Width / 24, bounds.Height / 24);
            c.StrokeColor = Ink;
            c.StrokeSize = 1.8f;
            c.StrokeLineCap = LineCap.Round;
            void L(float x, float y, float a, float b) => c.DrawLine(x,y,a,b);
            switch (name)
            {
                case "sun":
                    c.Scale(0.6f, 0.6f);
                    c.Translate(0, 2);
                    c.StrokeLineCap = LineCap.Butt;
                    c.StrokeSize = 5;
                    c.StrokeColor = Accent;
                    c.FillColor = Accent;
                    c.FillCircle(20, 23, 18.5f);
                    c.FillColor = Cream;
                    c.FillRectangle(0, 25.5f, 40, 16);
                    L(2,32,39,32); L(20,5,20,0); L(5,9,1,5); L(35,9,39,5);
                    break;
                case "more":
                    c.FillColor = Ink;
                    foreach (var x in new[] { 4, 12, 20 }) c.FillCircle(x, 12, 2.4f);
                    break;
                case "close": L(4,4,20,20); L(4,20,20,4); break;
                case "prev": L(3,12,21,12); L(8,8,3,12); L(3,12,8,16); break;
                case "next": L(3,12,21,12); L(16,8,21,12); L(21,12,16,16); break;
                case "date":
                    c.DrawRoundedRectangle(2.5f,4,19,18,2);
                    L(3,9,21,9); L(7,2,7,6); L(17,2,17,6); break;
                case "repeat":
                    c.DrawArc(2,3,20,19,30,175,false,false);
                    c.DrawArc(2,2,20,19,210,355,false,false);
                    L(20,3,20,8); L(20,8,15,8); L(4,21,4,16); L(4,16,9,16); break;
                case "bell":
                    var path = new PathF();
                    path.MoveTo(2,19); path.CurveTo(7,14,2,4,12,4);
                    path.CurveTo(22,4,17,14,22,19); path.Close();
                    c.DrawPath(path); L(12,2,12,4); L(11,22,13,22); break;
                default:
                    if (name == "alarm") { L(2,6,6,2); L(18,2,22,6); }
                    c.DrawCircle(12,12,name == "alarm" ? 9 : 10);
                    L(12,7,12,12); L(12,12,15,15); break;
            }
        }
    }
}



