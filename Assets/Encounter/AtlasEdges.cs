// Match the gallery compositor and player on the same straight-alpha atlas.
// Never move vertices or smooth interior pixels. For a translucent fringe,
// seed the colour from its nearest solid neighbour, preserving coverage.
public static class AtlasEdges {
 public static void Restore(byte[] pixels,int w,int h){
  int row=w*4;
  if(w<5 || h<5 || pixels.Length!=row*h)throw new System.IO.InvalidDataException("Invalid atlas");
  int[] offsets={-4,4,-row,row,-row-4,-row+4,row-4,row+4,-8,8,-2*row,2*row,
    -row-8,-row+8,row-8,row+8,-2*row-4,-2*row+4,2*row-4,2*row+4};
  for(int y=2;y<h-2;y++){
   int end=(y+1)*row-8;
   for(int a=y*row+11;a<end;a+=4){
    int alpha=pixels[a];
    if(alpha==0 || alpha>=124)continue;
    int sample=a,best=160;
    for(int k=0;k<offsets.Length;++k){
     int q=a+offsets[k];
     if(pixels[q]>best){best=pixels[q];sample=q;}
     if((k==3||k==7||k==11)&&best>=208)break;
    }
    if(sample==a)continue;
    pixels[a-3]=pixels[sample-3];pixels[a-2]=pixels[sample-2];pixels[a-1]=pixels[sample-1];
   }
  }
 }
}
