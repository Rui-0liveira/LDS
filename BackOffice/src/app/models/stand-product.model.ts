export interface StandProductDto {
  id: string;       
  name: string;
  price: number;
  isActive: boolean;
  productType: string;
}

export interface ProductDetailsDto {
    id: string;
    name: string;
    description: string;
    price: number;
    productType: string;
    isActive: boolean;
}

export interface ProductUpdateDto {
    name: string;
    description: string;
    price: number;
    productType: string;
}