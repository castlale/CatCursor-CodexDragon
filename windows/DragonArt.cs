using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

// Vector parts in the bind pose. A path is an initial point, cubic segments
// (two controls and an endpoint), and optional L (line) or Z (close).
sealed class DragonArt : IDisposable
{
    readonly Graphics g;
    readonly Matrix origin;
    readonly Pen pen = new Pen(Color.Black) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
    readonly SolidBrush brush = new SolidBrush(Color.White);
    readonly Pen rim;
    public bool border;
    const int Ink=0x46405f, Soft=0x8c82ac, Line=0x686085, White=0xfffeff,
        Pearl=0xf3f1ff, Lilac=0xd6d1f0, Mid=0xb2a5da, Shade=0x9384be,
        Skin=0xffe4d4, Rose=0xf5b5ad, Cheek=0xf79491, Iris=0x432933;
    public DragonArt(Graphics g,Style s)
    {
        this.g=g; origin=g.Transform;
        rim=new Pen(Style.Rgb(s.outline),5+16*Math.Min(3,Math.Max(0,s.outlineWidth))) {
            LineJoin=LineJoin.Round, StartCap=LineCap.Round, EndCap=LineCap.Round };
    }
    public void Dispose() { origin.Dispose(); pen.Dispose(); brush.Dispose(); rim.Dispose(); }
    public void Place(float x,float y,float angle,bool right)
    {
        g.Transform=origin; g.TranslateTransform(x,y); g.RotateTransform(angle);
        if (right) Flip();
    }
    void Flip() { g.TranslateTransform(416,0); g.ScaleTransform(-1,1); }
    static Color Rgb(int rgb) => Color.FromArgb(unchecked((int)0xff000000)|rgb);
    // Studio, tray and overlay may draw concurrently. Native paths must not
    // be shared between threads. Only literal paths are kept in this cache.
    [ThreadStatic] static Dictionary<string,GraphicsPath> shapes;
    static GraphicsPath Path(string key)
    {
        if (shapes==null) shapes=new Dictionary<string,GraphicsPath>();
        if (shapes.TryGetValue(key,out var path)) return path;
        path=new GraphicsPath();
        var args=key.Split(' '); int k=0;
        PointF Next()=>new PointF(float.Parse(args[k++],CultureInfo.InvariantCulture),float.Parse(args[k++],CultureInfo.InvariantCulture));
        var p=Next();
        while(k<args.Length)
        {
            PointF q;
            if(args[k]=="Z"){path.CloseFigure();break;}
            if(args[k]=="L"){k++;q=Next();path.AddLine(p,q);}
            else {var a=Next();var b=Next();q=Next();path.AddBezier(p,a,b,q);}
            p=q;
        }
        shapes.Add(key,path);return path;
    }
    void P(string d,int fill,int edge=0,float w=3)
    {
        var path=Path(d);
        if(fill!=0){brush.Color=Rgb(fill);g.FillPath(brush,path);}
        if(edge!=0){pen.Width=w;pen.Color=Rgb(edge);g.DrawPath(pen,path);}
    }
    void S(string d,int fill,int edge=Ink,float w=5)
    {
        if(border)g.DrawPath(rim,Path(d));else P(d,fill,edge,w);
    }
    void L(string d,int col=Line,float w=3)=>P(d,0,col,w);
    void O(float x,float y,float rx,float ry,int fill,int edge=0,float w=3)
    {
        if(fill!=0){brush.Color=Rgb(fill);g.FillEllipse(brush,x-rx,y-ry,rx*2,ry*2);}
        if(edge!=0){pen.Width=w;pen.Color=Rgb(edge);g.DrawEllipse(pen,x-rx,y-ry,rx*2,ry*2);}
    }

    public void TailBase()
    {
        S("185 335 143 344 124 383 84 394 62 404 81 451 117 434 155 419 164 382 210 369 Z",Mid);
        if(!border)P("94 406 128 395 148 350 186 350 156 364 142 416 95 426 Z",Lilac);
    }
    public void TailMid()
    {
        S("115 388 92 402 64 411 36 395 18 407 21 427 36 436 66 450 95 445 121 431",Mid);
        if(border)return;
        P("27 410 56 425 83 419 115 399 L 121 426 85 442 41 438 27 410",Lilac);
        L("55 412 55 424 49 427 44 431",Soft);L("77 413 79 422 76 434 74 439",Soft);
    }
    public void TailTip()
    {
        S("58 403 38 393 27 389 20 364 3 379 2 419 37 436 45 439 51 441 59 441",Mid);
        if(!border)P("20 364 12 397 25 422 53 434 28 418 40 404 20 364",Pearl);
    }
    public void Hair()
    {
        S("94 143 63 222 93 232 55 283 23 325 64 376 25 372 39 400 77 386 85 363 102 398 151 402 169 374 193 405 243 406 270 368 295 393 332 389 345 367 363 386 393 380 395 352 361 372 400 306 367 269 333 233 351 186 321 135 Z",Lilac);
        if(border)return;
        P("88 183 136 220 273 224 333 166 345 242 321 350 289 354 L 139 351 99 334 69 285 88 183 Z",Shade);
        for(int i=0;i<2;i++,Flip())
        {
            P("87 203 82 274 14 294 55 358 40 306 90 312 110 265 105 313 70 349 93 370 151 307 105 249 87 203",Pearl);
            L("81 276 33 326 91 345 59 373",Soft,3);
        }
    }
    public void Wing()
    {
        S("152 304 119 302 97 225 49 248 L 61 261 39 265 20 280 11 303 44 291 55 302 62 321 78 310 98 321 104 341 120 323 133 329 145 342 Z",Mid);
        if(border)return;
        P("20 294 69 262 66 283 68 310 85 290 98 309 106 327 112 312 126 314 139 323 112 292 101 249 62 255 L 69 265 Z",Lilac);
        L("13 300 42 277 70 273 88 265 117 281 133 308 151 312",Pearl,5);
        L("62 318 60 297 69 277 87 266 82 278 91 314 104 339",Line,3.7f);
        L("87 266 108 279 126 306 140 329",Soft,2.5f);
    }
    public void Train()
    {
        S("164 318 122 350 101 404 62 439 L 84 453 L 79 463 112 476 168 469 204 457 238 469 291 476 338 463 L 332 452 L 355 439 315 404 294 347 248 318 Z",Mid);
        if(border)return;
        for(int i=0;i<2;i++,Flip())
        {
            P("163 325 114 372 113 410 70 438 L 97 445 L 86 460 L 115 462 L 148 390 Z",Pearl,Line);
            P("136 370 L 89 441 L 100 438 L 93 460 L 111 457 Z",Lilac);
            L("156 371 L 124 461",Shade,4);
        }
    }
    public void Thigh()
    {
        S("160 350 L 202 353 L 199 423 192 440 154 432 155 416 Z",Skin);
        if(!border)P("157 359 L 200 360 L 200 402 181 399 166 404 156 397 Z",Rose);
    }
    public void Boot()
    {
        S("155 409 164 401 189 403 199 412 L 193 465 L 151 463 Z",Skin);
        S("150 444 157 437 163 448 174 443 187 435 191 448 198 446 L 195 465 198 485 179 487 159 480 138 478 141 461 150 444 Z",Pearl);
        if(border)return;
        P("145 465 161 473 184 476 194 463 192 481 161 483 146 469",Mid);
        P("154 414 L 174 418 L 183 410 L 199 420 L 196 430 L 181 421 L 173 428 L 154 422 Z",White,Soft,3);
        O(172,451,10,9,Lilac,Line,3.5f);O(172,451,4,4,White);
    }
    public void Bodice()
    {
        S("178 226 L 235 226 222 270 251 251 265 287 L 245 337 223 354 193 352 167 336 L 151 286 163 251 191 270 178 226 Z",Skin);
        if(border)return;
        P("182 255 L 209 267 L 233 255 L 251 284 L 243 332 L 170 332 L 163 285 Z",White,Line,4);
        P("183 251 L 208 260 L 233 251 L 232 266 L 208 274 L 183 265 Z",Mid,Ink);
        P("208 263 L 218 278 L 208 294 L 198 278 Z",White,Soft);
        L("171 282 185 276 202 287 208 310 213 287 230 276 245 282",Lilac,6);
    }
    public void Skirt()
    {
        S("170 321 196 330 222 329 245 321 270 339 277 387 298 407 L 282 409 L 285 422 L 260 417 L 244 429 L 226 419 L 207 426 L 190 419 L 171 427 L 155 414 L 131 421 L 132 408 L 118 407 144 376 142 348 170 321 Z",White,Ink,4);
        if(border)return;
        P("165 328 L 208 345 L 249 327 L 261 341 L 207 355 L 153 341 Z",Mid);
        for(int i=0;i<2;i++,Flip())
        {
            P("162 344 L 126 403 L 146 398 L 143 413 168 391 157 379 171 348 Z",Lilac);
            P("191 352 L 168 414 L 191 410 Z",Lilac);
            L("165 324 178 338 187 341 209 345",Line,4);
            L("170 334 L 178 368",Soft,4);O(179,370,4,7,Shade);
            Knot(165,329,0.62f);
        }
    }
    public void Shoulder()
    {
        S("145 282 150 260 174 264 178 282 L 149 327 140 341 108 322 121 308 Z",Skin);
        if(!border)P("131 290 150 301 151 288 164 306 L 144 327 L 118 318 Z",Pearl,Line);
    }
    public void Sleeve()
    {
        S("124 330 109 324 82 342 94 359 104 373 122 367 126 350 L 135 340 Z",Skin);
        S("120 301 139 301 149 310 156 324 157 337 143 338 134 354 L 123 346 L 109 347 L 104 338 L 92 332 93 319 109 318 120 301 Z",White);
        if(border)return;
        P("149 322 142 337 133 323 127 341 L 103 330 L 96 333 L 109 340 L 126 344 L 134 351 Z",Lilac);
        L("118 302 117 316 144 309 151 326",Soft);L("98 352 L 104 358",Rose,3);
    }
    public void Face()
    {
        for(int i=0;i<2;i++,Flip())
        {
            S("93 139 97 172 71 170 48 189 L 67 191 43 220 75 272 51 289 88 292 114 262 113 224 L 135 178 Z",Pearl);
            S("98 174 L 46 177 62 207 81 222 110 210 Z",Skin);
            if(!border)P("60 186 L 89 191 L 90 207 Z",Rose);
            S("123 114 89 103 67 76 86 60 L 85 50 101 45 112 31 105 11 138 19 151 54 149 85 Z",Lilac);
            if(!border)
            {
                P("108 16 131 53 83 66 113 102 L 137 96 123 81 153 45 108 16",White);
                L("87 60 103 55 128 62 144 72",Soft,3.5f);L("111 40 123 39 131 42 139 49",Soft,3);
                L("89 81 103 73 121 77 141 91",Soft,3.5f);
            }
        }
        S("203 42 201 15 241 -23 267 14 240 5 221 31 222 56 Z",White);
        S("209 33 127 26 80 87 84 160 66 197 109 235 142 245 178 260 231 259 270 248 319 232 351 214 331 165 337 91 287 33 209 33 Z",Pearl);
        if(border)return;
        P("108 129 111 80 298 71 315 136 L 319 201 304 244 253 255 206 255 140 254 85 225 97 180 Z",Skin,Ink,4);
        P("100 187 L 118 178 L 173 144 L 194 161 L 221 150 L 239 162 L 285 144 L 313 192 L 316 98 L 109 90 Z",0xf1b6ae);
    }
    public void Bangs()
    {
        S("203 35 149 32 96 62 84 129 L 55 166 L 81 160 72 208 110 229 83 254 140 239 99 209 119 169 133 146 141 120 150 122 150 149 182 154 191 157 177 140 179 130 181 125 194 148 215 160 242 162 L 234 148 264 128 259 108 263 105 273 132 286 150 300 164 313 198 278 229 330 255 311 223 347 201 333 166 L 362 174 333 146 346 101 289 62 264 43 227 35 203 35 Z",White,Ink,4.7f);
        if(border)return;
        P("83 145 104 127 105 84 157 62 106 100 149 145 98 185 94 224 107 226 96 240 132 210 83 202 133 145 L 150 122 147 150 169 150 183 151 146 112 165 79 189 53 165 67 142 86 126 115 Z",Lilac);
        P("210 39 275 46 297 76 305 123 288 113 283 104 270 70 273 91 282 124 308 156 327 190 297 211 318 239 312 209 347 188 326 154 L 348 165 323 130 334 103 286 65 260 44 238 39 210 39 Z",Lilac);
        P("190 45 177 77 164 105 192 131 202 146 215 153 232 155 211 138 226 125 231 111 216 127 178 95 190 45",Pearl);
        L("214 51 190 58 174 99 192 129 207 151 219 152 233 156",0xb8afd5,3);
        L("252 84 251 116 245 137 228 140",0xb8afd5,3);
        L("143 87 132 112 137 125 123 149",Soft,2.6f);
        L("281 101 286 115 295 133 303 144",Soft,2.7f);
        L("117 110 L 130 98",White,8);L("155 82 L 164 76",White,6);
    }
    public void Expression(EyeMode mode,float open,float mouth)
    {
        for(int i=0;i<2;i++,Flip())
        {
            O(136,212,19,9,0xffc7b4);
            L("124 211 L 128 206",Cheek,2.5f);L("135 215 L 140 207",Cheek,2.5f);
            if(mode==EyeMode.happy) L("121 192 136 169 159 169 176 190",Iris,8.5f);
            else if(mode==EyeMode.dizzy) L("174 190 191 163 134 157 126 179 116 210 176 205 162 181 156 172 140 179 145 189",Iris,6.3f);
            else if(open<0.18f) L("122 181 133 195 150 195 174 184",Iris,6.3f);
            else
            {
                O(150,187,29,14*open,White,Iris,5.5f);
                float y=186-14*open;
                pen.Width=8.8f;pen.Color=Rgb(Iris);
                g.DrawBezier(pen,121,184,126,y-3,171,y-7,178,183);
                P("126 180 L 109 175 L 123 190 Z",Iris);
            }
        }
        if(mouth>0.12f||mode==EyeMode.happy)
        {
            float k=Math.Max(mouth,0.38f);
            O(208,216,13,4+9*k,Iris);
            O(208,218+3*k,8,2+5*k,0xff9195);
        }
        else L("201 218 204 212 211 212 215 217",Iris,4);
    }
    void Knot(float x,float y,float scale)
    {
        var state=g.Save();
        g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        var curl=Path("0 -1 22 -23 36 10 13 13");
        O(0,0,23,23,Pearl,Ink,6);
        for(int pass=0;pass<2;pass++)
        {
            pen.Color=Rgb(pass==0 ? Ink:White);pen.Width=pass==0 ? 13 : 6.5f;
            for(int j=0;j<6;j++){g.DrawPath(pen,curl);g.RotateTransform(60);}
        }
        O(0,0,5,5,Ink);
        g.Restore(state);
    }
    public void Hairpin(float swing)
    {
        var st=g.Save();
        g.TranslateTransform(323,147);g.RotateTransform(swing);g.TranslateTransform(-323,-147);
        L("323 155 L 323 182",Ink,6);
        O(323,177,6,7,White,Ink,3);
        P("323 183 315 189 317 204 311 216 316 220 330 220 335 216 330 207 332 191 323 183 Z",Lilac,Ink,4);
        L("322 195 L 321 215",White,3);
        g.Restore(st);Knot(323,146,1.03f);
    }
}
